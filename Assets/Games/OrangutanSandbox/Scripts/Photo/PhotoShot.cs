using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace OrangutanSandbox
{
    /// <summary>
    /// Turns what a camera sees into a picture and a file. It is drawn once; reading it back, packing and writing happen beside
    /// the game, so no frame waits for the disk.
    /// </summary>
    public sealed class PhotoShot : IDisposable
    {
        private const int BytesPerPixel = 4, MostAtOnce = 4, MostLines = 1080;

        private static readonly ProfilerMarker Drawing = new("Photo.Draw"), Copying = new("Photo.Copy");

        private sealed class Job
        {
            public string File;
            public byte[] Pixels;
            public AsyncGPUReadbackRequest Reading;
            public Task Writing;
        }

        private readonly PhotoAlbum album;
        private readonly RenderTexture picture;
        private readonly int quality;
        private readonly List<Job> jobs = new();
        private readonly Stack<byte[]> spare = new();
        private RenderTexture still;
        private Camera open;
        private bool isDrawn;

        public PhotoShot(PhotoAlbum album, Vector2Int size, int quality)
        {
            this.album = album;
            this.quality = quality;
            picture = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32) { name = "Photo" };
        }

        /// <summary>The picture that was taken last.</summary>
        public RenderTexture Picture => picture;
        /// <summary>Some are not on the disk yet.</summary>
        public bool IsBusy => jobs.Count > 0;

        /// <summary>A picture is on the disk now, or could not be saved.</summary>
        public event Action<bool> Finished;

        /// <summary>The lens draws this frame here and not on the screen, which has to show it meanwhile. Null at other times.</summary>
        public RenderTexture Still => still;

        /// <summary>Before the frame is drawn. A second drawing of the town for the picture would take 5 ms and more.</summary>
        public void Open(Camera lens)
        {
            int height = Mathf.Clamp(Screen.height, picture.height, MostLines);
            int width = Mathf.Max(1, Mathf.RoundToInt(height * (float)Screen.width / Mathf.Max(1, Screen.height)));
            still = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            lens.targetTexture = still;
            isDrawn = false;
            RenderPipelineManager.endCameraRendering += OnDrawn;
            open = lens;
        }

        /// <summary>In the frame after it. "part" is how much of the height of the view belongs to the picture.</summary>
        public void Close(float part)
        {
            using ProfilerMarker.AutoScope _ = Drawing.Auto();
            var request = new RenderPipeline.StandardRequest { destination = still };
            if (!isDrawn && RenderPipeline.SupportsRenderRequest(open, request))
            {
                RenderPipeline.SubmitRenderRequest(open, request);      // nothing is drawn while the window is hidden
            }
            float across = part * picture.width / picture.height * still.height / still.width;
            RenderTexture before = RenderTexture.active;
            Graphics.Blit(still, picture, new Vector2(across, part), new Vector2((1f - across) * 0.5f, (1f - part) * 0.5f));
            RenderTexture.active = before;
            Drop();
            if (jobs.Count < MostAtOnce)       // a disk that slow gets no more to do
            {
                jobs.Add(new Job { File = album.NextFile(), Reading = AsyncGPUReadback.Request(picture, 0, TextureFormat.RGBA32) });
            }
        }

        /// <summary>The lens draws on the screen again.</summary>
        public void Drop()
        {
            if (still == null)
            {
                return;
            }
            RenderPipelineManager.endCameraRendering -= OnDrawn;
            if (open != null)
            {
                open.targetTexture = null;
            }
            RenderTexture.ReleaseTemporary(still);
            still = null;
            open = null;
        }

        private void OnDrawn(ScriptableRenderContext context, Camera camera) => isDrawn |= camera == open;

        /// <summary>Once a frame.</summary>
        public void Tick()
        {
            for (int i = jobs.Count - 1; i >= 0; i--)
            {
                Job job = jobs[i];
                if (job.Writing == null)
                {
                    if (!job.Reading.done)
                    {
                        continue;
                    }
                    if (job.Reading.hasError)
                    {
                        Finish(i, false);
                        continue;
                    }
                    StartWriting(job);
                }
                else if (job.Writing.IsCompleted)
                {
                    Finish(i, IsWritten(job));
                }
            }
        }

        /// <summary>Waits for what is under way, so that the last picture before the end of the game is kept too.</summary>
        public void Dispose()
        {
            Drop();
            for (int i = jobs.Count - 1; i >= 0; i--)
            {
                Job job = jobs[i];
                if (job.Writing == null)
                {
                    job.Reading.WaitForCompletion();
                    if (!job.Reading.hasError)
                    {
                        StartWriting(job);
                    }
                }
                if (job.Writing != null && ((IAsyncResult)job.Writing).AsyncWaitHandle.WaitOne(2000))
                {
                    if (IsWritten(job))
                    {
                        album.Add(job.File);
                    }
                }
            }
            jobs.Clear();
            picture.Release();
            UnityEngine.Object.Destroy(picture);
        }

        private void StartWriting(Job job)
        {
            using ProfilerMarker.AutoScope _ = Copying.Auto();
            int length = picture.width * picture.height * BytesPerPixel;
            byte[] pixels = job.Pixels = spare.Count > 0 ? spare.Pop() : new byte[length];
            job.Reading.GetData<byte>().CopyTo(pixels);
            string file = job.File;
            uint width = (uint)picture.width, height = (uint)picture.height;
            int percent = quality;
            job.Writing = Task.Run(() => PhotoAlbum.Write(file, ImageConversion.EncodeArrayToJPG(pixels, GraphicsFormat.R8G8B8A8_UNorm, width, height, 0, percent)));
        }

        private static bool IsWritten(Job job)
        {
            if (!job.Writing.IsFaulted)
            {
                return true;
            }
            Exception why = job.Writing.Exception.GetBaseException();
            if (!PhotoAlbum.IsDisk(why))
            {
                Debug.LogException(why);
            }
            return false;
        }

        private void Finish(int i, bool isSaved)
        {
            Job job = jobs[i];
            jobs.RemoveAt(i);
            if (job.Pixels != null)
            {
                spare.Push(job.Pixels);
            }
            if (isSaved)
            {
                album.Add(job.File);
            }
            Finished?.Invoke(isSaved);
        }
    }
}
