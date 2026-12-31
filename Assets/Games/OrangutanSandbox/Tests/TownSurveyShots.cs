using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    public partial class TownSurvey
    {
        static readonly (string name, float[] ape, float[] eye, float[] at)[] Views =
        {
            ("front_cafe", new[] { -37f, .2f, 3f }, new[] { -37.5f, 2.6f, -6f }, new[] { -37.5f, 4.2f, 9f }),
            ("front_books", new[] { -21f, .2f, 3f }, new[] { -21f, 2.6f, -6f }, new[] { -21f, 4.4f, 9f }),
            ("front_outfitter", new[] { 0f, .2f, 3f }, new[] { .5f, 2.6f, -6f }, new[] { .5f, 4.2f, 9f }),
            ("front_bakery", new[] { 17f, .2f, 3f }, new[] { 17.5f, 2.6f, -6f }, new[] { 17.5f, 4.6f, 9f }),
            ("front_boathouse", new[] { 38f, .2f, 3f }, new[] { 39.5f, 2.6f, -6f }, new[] { 39.5f, 4.2f, 9f }),
            ("hold_cafe_awning", new[] { -38f, .2f, 4.4f }, new[] { -42.5f, 1.9f, 1.2f }, new[] { -35f, 3.2f, 7f }),
            ("hold_balcony_cafe", new[] { -34f, 4.65f, 8f }, new[] { -40.5f, 5.6f, 2.6f }, new[] { -33.5f, 5.2f, 8f }),
            ("hold_beam_books", new[] { -27f, .2f, 3f }, new[] { -30.5f, 2.0f, -1.5f }, new[] { -24.5f, 6.6f, 8f }),
            ("hold_beam_books_roof", new[] { -26f, 8.95f, 12f }, new[] { -29.5f, 10.3f, 14.5f }, new[] { -25f, 8.6f, 8f }),
            ("hold_roof_books", new[] { -21f, 8.95f, 12f }, new[] { -24.8f, 10.2f, 10.4f }, new[] { -17f, 10.6f, 12f }),
            ("hold_alley_west_street", new[] { -10.5f, .2f, 4f }, new[] { -10.5f, 1.8f, -.5f }, new[] { -10.5f, 7f, 12.6f }),
            ("hold_alley_west_roof", new[] { -14.5f, 8.95f, 12.6f }, new[] { -18.4f, 10.4f, 14.2f }, new[] { -10f, 10.5f, 12.6f }),
            ("hold_pergola", new[] { -6.7f, 8.35f, 13f }, new[] { -10.4f, 9.9f, 9.6f }, new[] { -.5f, 9.8f, 13.4f }),
            ("hold_roof_bakery", new[] { 10.4f, 9.5f, 12.4f }, new[] { 9.6f, 11.2f, 8.4f }, new[] { 17f, 10.9f, 12.4f }),
            ("hold_alley_east_roof", new[] { 24.4f, 9.5f, 11.6f }, new[] { 20.6f, 11f, 13.6f }, new[] { 29f, 10.4f, 11f }),
            ("hold_roof_boathouse", new[] { 33.4f, 8.1f, 10.8f }, new[] { 32f, 9.8f, 15.4f }, new[] { 37f, 9.6f, 10.2f }),
            ("hold_hoist", new[] { 41f, .2f, 1f }, new[] { 37.6f, 1.9f, -2.6f }, new[] { 44.5f, 6.6f, 6.4f }),
            ("hold_awning_out", new[] { 1f, .2f, 4.4f }, new[] { -4.5f, 1.9f, 1.2f }, new[] { 3f, 3.2f, 7f }),
            ("hold_balcony_bakery", new[] { 17f, .2f, 4f }, new[] { 11.5f, 2.2f, 1.4f }, new[] { 18f, 5f, 8.6f }),
            ("hold_cornice_books", new[] { -21f, .2f, 4f }, new[] { -21f, 6.6f, 3.6f }, new[] { -21f, 8.6f, 9.4f }),
            ("hold_cornice_5", new[] { -36.5f, 7.95f, 12.5f }, new[] { -38f, 9.4f, 15.2f }, new[] { -33.6f, 8.2f, 10.6f }),
            ("hold_back_outfitter", new[] { 1.5f, .2f, 28.5f }, new[] { 4.5f, 1.9f, 32f }, new[] { 0f, 5.2f, 25.4f }),
            ("hold_back_cafe", new[] { -37f, .2f, 28f }, new[] { -34f, 1.9f, 31.4f }, new[] { -37.5f, 5f, 24.4f }),
            ("hold_lamp", new[] { 12f, .1f, -2.6f }, new[] { 8.6f, 1.7f, -1f }, new[] { 13f, 3.2f, -4.6f }),
            ("hold_lampN", new[] { 20f, .1f, 52f }, new[] { 16.4f, 1.7f, 53.4f }, new[] { 20f, 3.2f, 48.8f }),
            ("hold_tree", new[] { 23f, .1f, -3f }, new[] { 20.4f, 1.6f, -1f }, new[] { 24f, 2.8f, -5.6f }),
            ("hold_crane", new[] { 86f, .1f, 1f }, new[] { 82f, 2.0f, -3f }, new[] { 90.5f, 5.6f, 4f }),
            ("hold_cedar", null, new[] { -79f, 3.4f, 52.5f }, new[] { -75.5f, 5f, 58f }),
            ("wall_outfitter_side", new[] { 10.6f, .2f, 6f }, new[] { 13f, 3.8f, 4.5f }, new[] { 9f, 5.5f, 9.6f }),
            ("wall_outfitter_side_roof", new[] { 8f, 8.9f, 14f }, new[] { 12f, 11.4f, 21f }, new[] { 8.6f, 8.8f, 24.6f }),
            ("alley_east_street", new[] { 28.5f, .2f, 5f }, new[] { 28.5f, 1.8f, 0f }, new[] { 28.5f, 6.4f, 11f }),
            ("docks_boats", new[] { 2f, -.6f, -14f }, new[] { -1.5f, 1.4f, -11f }, new[] { 5f, .9f, -21f }),
            ("docks_boats_far", new[] { -40f, -.6f, -16f }, new[] { -44f, 2.2f, -11.2f }, new[] { -38f, 1.4f, -23f }),
            ("yard", new[] { 100f, .1f, 10f }, new[] { 96.4f, 2.1f, 6f }, new[] { 106f, 3.6f, 14f }),
            ("yard_containers", new[] { 104f, .1f, 38f }, new[] { 98f, 2.4f, 33f }, new[] { 108f, 2.6f, 44f }),
            ("yard_cradle_boat", new[] { 108f, .1f, 1.6f }, new[] { 104f, 2.1f, 4.6f }, new[] { 112.4f, 2.6f, -2f }),
            ("edge_north_wall", new[] { 20f, .6f, 73f }, new[] { 16f, 2.6f, 69.6f }, new[] { 24f, 2.2f, 78f }),
            ("edge_north_from_roof", new[] { 4f, 9.2f, 68.6f }, new[] { 4f, 10.8f, 64.8f }, new[] { 4f, 6.4f, 78f }),
            ("edge_yard_fence", new[] { 105.4f, 5.1f, 43.3f }, new[] { 103f, 6.8f, 40f }, new[] { 107f, 4.6f, 48f }),
            ("edge_west", new[] { -93f, .6f, 28f }, new[] { -89f, 2.3f, 25.6f }, new[] { -99f, 1.6f, 31f }),
            ("edge_southwest", new[] { -84f, .4f, -9f }, new[] { -80.6f, 2.2f, -6.4f }, new[] { -90f, .6f, -14f }),
            ("edge_east_quay", new[] { 118f, .1f, 6f }, new[] { 114.4f, 2f, 9f }, new[] { 124f, .8f, 2f }),
            ("home_eave", new[] { -45.6f, .4f, 39f }, new[] { -45.4f, 1.9f, 35.6f }, new[] { -48.6f, 4.4f, 42f }),
            ("home_porch", new[] { -38f, .4f, 34.8f }, new[] { -34.6f, 1.9f, 31.6f }, new[] { -38.4f, 3.4f, 38f }),
            ("garden_clothesline", new[] { 5f, .4f, 38.6f }, new[] { 1.6f, 1.9f, 36.4f }, new[] { 6f, 1.8f, 42f }),
            ("backs_books_bakery", new[] { 20f, .2f, 29f }, new[] { 27f, 2.2f, 33f }, new[] { 16f, 5f, 24f }),
            ("play_green", new[] { 58f, .3f, 24f }, new[] { 54f, 2.2f, 21f }, new[] { 63f, 1.8f, 28f }),
            ("bandstand", new[] { 71f, .3f, 26f }, new[] { 67.4f, 2.1f, 22.6f }, new[] { 74.5f, 3f, 31f }),
            ("square", new[] { -58f, .3f, 12f }, new[] { -61f, 2.2f, 8.6f }, new[] { -54f, 1.8f, 20f }),
            ("treehouse", new[] { -44f, 10.6f, 90f }, new[] { -48f, 12.2f, 86.4f }, new[] { -36f, 15f, 98f }),
            ("rocks_shore", new[] { 100f, .1f, -6f }, new[] { 97f, 2.1f, -3.4f }, new[] { 104f, -.4f, -11f }),
        };

        static readonly (string name, float[] ape, float[] eye, float[] at)[] More =
        {
            ("hold_back_outfitter", new[] { .5f, .2f, 27.2f }, new[] { 3.4f, 2.2f, 28.2f }, new[] { -.4f, 4.4f, 25.2f }),
            ("hold_back_cafe", new[] { -36.5f, .2f, 26.4f }, new[] { -34f, 2.2f, 27.4f }, new[] { -37.6f, 4.8f, 24.2f }),
            ("hold_alley_west_roof", new[] { -14.8f, 8.95f, 14.5f }, new[] { -17.6f, 10.8f, 17f }, new[] { -10f, 10.6f, 12.2f }),
            ("hold_alley_east_roof", new[] { 24f, 9.5f, 13.4f }, new[] { 21.4f, 11.3f, 16f }, new[] { 29f, 10.6f, 10.6f }),
            ("bollard", new[] { -44.6f, .1f, -3.4f }, new[] { -43f, 1.5f, -1.8f }, new[] { -46.4f, .7f, -5f }),
            ("slit_outfitter_bakery", new[] { 10.6f, .2f, 5.4f }, new[] { 8.2f, 5.4f, 6.2f }, new[] { 9.3f, 6f, 10f }),
            ("shed_back", new[] { 112f, .1f, 25.6f }, new[] { 107f, 2.1f, 29f }, new[] { 111f, 3.6f, 23f }),
            ("behind_containers", new[] { 105.3f, .3f, 44.7f }, new[] { 101.6f, 1.6f, 45f }, new[] { 108f, 1.2f, 44.8f }),
            ("books_gap_frame", new[] { -17.5f, 8.95f, 14.6f }, new[] { -17.5f, 10.6f, 18.4f }, new[] { -17.5f, 10.4f, 12f }),
            ("home_roof", new[] { -38f, 7.4f, 40f }, new[] { -33.4f, 8.6f, 35.4f }, new[] { -39f, 6f, 41f }),
        };

        [UnityTest, Timeout(600000)]
        public IEnumerator F_MoreShots()
        {
            yield return StyleCapture.Load(30);
            yield return Take(More);
        }

        static IEnumerator Take((string name, float[] ape, float[] eye, float[] at)[] views)
        {
            var game = SandboxGame.Instance;
            foreach (var v in views)
            {
                if (v.ape != null)
                {
                    game.Ape.Teleport(new Vector3(v.ape[0], v.ape[1], v.ape[2]));
                    yield return StyleCapture.Wait(0.35f);
                }
                StyleCapture.Frame(new Vector3(v.eye[0], v.eye[1], v.eye[2]), new Vector3(v.at[0], v.at[1], v.at[2]), 60f);
                yield return null;
                StyleCapture.Shot(v.name, 1280, 720, false);
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator C_Shots()
        {
            yield return StyleCapture.Load(30);
            var game = SandboxGame.Instance;
            yield return null;
            yield return Take(Views);
            // from straight above, for the map of verdicts
            var cam = game.Cam.Cam;
            RenderSettings.fog = false;
            cam.orthographic = true;
            cam.farClipPlane = 400f;
            foreach (var (name, x, z, w, h) in new[] { ("above_block", 24f, 10f, 156f, 84f), ("above_street", 6f, 12f, 112f, 42f), ("above_all", 12f, 37f, 226f, 170f) })
            {
                cam.transform.SetPositionAndRotation(new Vector3(x, 100f, z), Quaternion.LookRotation(Vector3.down, Vector3.forward));
                cam.orthographicSize = h * 0.5f;
                int px = 2400, py = Mathf.RoundToInt(2400f * h / w);
                cam.aspect = w / h;
                yield return null;
                StyleCapture.Shot(name, px, py, false);
            }
            Assert.Pass();
        }

        /// <summary>Does the stunt still land when some of the roof holds are gone? One run each, on time, 9 m/s, 60 frames.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator D_StuntWithout() => Stunts("stunt.txt", new Dictionary<string, string[]>
            {
                { "all holds", new string[0] },
                { "without roof_books", new[] { "roof_books" } }, { "without pergola_0", new[] { "pergola_0" } }, { "without pergola_1", new[] { "pergola_1" } },
                { "without roof_bakery_0", new[] { "roof_bakery_0" } }, { "without roof_bakery_1", new[] { "roof_bakery_1" } }, { "without roof_boathouse", new[] { "roof_boathouse" } },
                { "without alley_west", new[] { "alley_west" } }, { "without alley_east", new[] { "alley_east" } },
                { "without three frames", new[] { "roof_books", "roof_bakery_0", "roof_boathouse" } },
                { "without all not on the route", new[] { "!" } },
            });

        /// <summary>The proposal of the report: which roof holds can go together, with every hold off the route gone too.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator E_Proposal() => Stunts("proposal.txt", new Dictionary<string, string[]>
            {
                { "proposal A", new[] { "!", "pergola_0", "roof_bakery_0", "roof_boathouse" } },
                { "proposal B", new[] { "!", "pergola_0", "roof_bakery_0" } },
                { "proposal C", new[] { "!", "pergola_1", "roof_bakery_1" } },
                { "proposal D", new[] { "!", "roof_bakery_0", "roof_boathouse" } },
            });

        IEnumerator Stunts(string file, Dictionary<string, string[]> sets)
        {
            var onRoute = new[] { "cafe_awning_bar", "balcony_cafe", "beam_books", "roof_", "alley_", "pergola_", "hoist" };
            var type = typeof(SignatureStuntTests);
            var runType = type.GetNestedType("Run", BindingFlags.NonPublic);
            var play = type.GetMethod("Play", BindingFlags.NonPublic | BindingFlags.Instance);
            var sb = new StringBuilder("speed | timing | fps | leap | holds taken, speed before/after | missed | closest to seat | result | end\n");
            foreach (var set in sets)
                foreach (float speed in new[] { 9f, 12f })
                {
                    UnityEngine.Events.UnityAction<Scene, LoadSceneMode> off = (_, __) =>
                    {
                        foreach (var g in Object.FindObjectsByType<Grip>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                            if (set.Value.Contains(g.name) || set.Value.Contains("!") && !onRoute.Any(g.name.StartsWith)) g.gameObject.SetActive(false);
                    };
                    SceneManager.sceneLoaded += off;
                    var run = System.Activator.CreateInstance(runType);
                    runType.GetField("Speed").SetValue(run, speed);
                    runType.GetField("Slip").SetValue(run, 0f);
                    runType.GetField("Fps").SetValue(run, 60);
                    var tests = new SignatureStuntTests();
                    yield return (IEnumerator)play.Invoke(tests, new[] { run });
                    SceneManager.sceneLoaded -= off;
                    sb.AppendLine(set.Key + ": " + runType.GetMethod("Line").Invoke(run, null));
                }
            Write(file, sb.ToString());
            Time.captureFramerate = 0;
            Assert.Pass();
        }
    }
}
