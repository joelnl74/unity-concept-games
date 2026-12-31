using UnityEngine;

namespace OrangutanSandbox
{
    public partial class SandboxFeedback
    {
        /// <summary>A picture is taken. "glass" is where the flash comes from, "way" where it points.
        /// A weak one is for something right in front of the glass, which would be white otherwise.</summary>
        public void Photo(Vector3 glass, Vector3 way, bool isWeak)
        {
            Happened?.Invoke(Moment.Photo, 0f);
            Tell(Moment.Photo, glass, way, 0f, isWeak);
            if (Use(Moment.Photo, Feel.Body))
            {
                pose.ReactPhoto();
            }
            if (Use(Moment.Photo, Feel.Sound))
            {
                game.Audio.PlayAt(config.Photo.Sound, glass, config.Photo.Volume, Pitch);
            }
            if (Use(Moment.Photo, Feel.Visual))
            {
                game.Fx.Flash(glass, isWeak ? config.WeakFlash : config.PhotoFlash);
            }
        }

        private void RepeatPhoto(in Report r)
        {
            if (IsOn(Moment.Photo, Feel.Sound))
            {
                game.Audio.PlayAt(config.Photo.Sound, r.Point, config.Photo.Volume, Pitch);
            }
            if (IsOn(Moment.Photo, Feel.Visual))
            {
                game.Fx.Flash(r.Point, r.IsSpecial ? config.WeakFlash : config.PhotoFlash);
            }
        }
    }
}
