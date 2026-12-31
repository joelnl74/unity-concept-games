using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Pictures of every swing spot, by day and four of them at 20:00, and what the street and the roofs cost to draw. Run it on
    /// two builds to compare them. Without OSB_SHOTS nothing is written.
    /// </summary>
    public class CleanShots
    {
        const float Dusk = 20f;

        static readonly (string name, Vector3 ape, Vector3 eye, Vector3 at, bool dusk)[] Views =
        {
            ("beam_books", new Vector3(-27f, .2f, 3f), new Vector3(-33.5f, 5.4f, 1f), new Vector3(-24.5f, 7.6f, 8f), false),
            ("beam_books_street", new Vector3(-27f, .2f, 3f), new Vector3(-31f, 2f, -4f), new Vector3(-24.5f, 6.6f, 8f), false),
            ("roof_books", new Vector3(-21f, 8.95f, 12f), new Vector3(-24.8f, 10.2f, 10.4f), new Vector3(-17f, 11f, 12f), true),
            ("alley_west_street", new Vector3(-10.5f, .2f, 4f), new Vector3(-10.5f, 1.8f, -2f), new Vector3(-10.5f, 7.6f, 12f), true),
            ("alley_west_roof", new Vector3(-14.5f, 8.95f, 12.6f), new Vector3(-19f, 11.2f, 8.6f), new Vector3(-10f, 10.9f, 13f), false),
            ("pergola", new Vector3(-6.7f, 8.35f, 13f), new Vector3(-10.4f, 9.9f, 9.6f), new Vector3(-.5f, 10f, 13.4f), true),
            ("roof_bakery", new Vector3(10.4f, 9.5f, 12.4f), new Vector3(8f, 11.2f, 8f), new Vector3(15f, 11.3f, 12.6f), false),
            ("alley_east_street", new Vector3(28.5f, .2f, 5f), new Vector3(28.5f, 1.8f, -4f), new Vector3(28.5f, 7.4f, 11f), false),
            ("alley_east_roof", new Vector3(24.4f, 9.5f, 11.6f), new Vector3(19.6f, 11.8f, 7.2f), new Vector3(29f, 10.9f, 11.4f), true),
            ("roof_boathouse", new Vector3(33.4f, 8.1f, 10.8f), new Vector3(30f, 10f, 15.6f), new Vector3(37f, 10f, 10.2f), false),
            ("hoist", new Vector3(41f, .2f, 1f), new Vector3(36.6f, 3f, -3.6f), new Vector3(44.5f, 7.6f, 6.4f), false),
            ("crane", new Vector3(86f, .1f, 1f), new Vector3(76f, 2.4f, -6f), new Vector3(88.5f, 5.6f, 4f), false),
            ("swing_set", new Vector3(56.8f, .3f, 25.4f), new Vector3(52.6f, 1.9f, 23.4f), new Vector3(57f, 1.9f, 27.8f), false),
            ("yard_shed", new Vector3(100f, .1f, 10f), new Vector3(93.6f, 2.6f, 13f), new Vector3(104f, 3.6f, 19.4f), false),
            ("clothes_line", new Vector3(-45f, .3f, 36f), new Vector3(-45f, 2.2f, 31f), new Vector3(-45f, 5f, 41f), false),
            ("door_books", new Vector3(-20.4f, .2f, 6f), new Vector3(-20.6f, 1.9f, 4.4f), new Vector3(-18.4f, 1.6f, 9.8f), false),
            ("door_outfitter", new Vector3(3f, .2f, 5f), new Vector3(-.2f, 1.9f, 3.8f), new Vector3(1.9f, 1.6f, 9.4f), false),
            ("door_boathouse", new Vector3(38.6f, .2f, 5f), new Vector3(35f, 1.9f, 3.8f), new Vector3(37f, 1.6f, 9.4f), false),
            ("outfitter_side", new Vector3(10.6f, .2f, 6f), new Vector3(13f, 3.8f, 4.5f), new Vector3(9f, 5.5f, 9.6f), false),
            ("outfitter_side_back", new Vector3(8f, 8.9f, 14f), new Vector3(12f, 11.4f, 28f), new Vector3(8.6f, 6.8f, 24.6f), false),
            ("cornice_books", new Vector3(-21f, .2f, 4f), new Vector3(-24f, 5.6f, 1.6f), new Vector3(-20f, 7.6f, 9.4f), false),
            ("back_cafe", new Vector3(-37f, .2f, 28f), new Vector3(-34f, 1.9f, 31.4f), new Vector3(-37.5f, 5f, 24.4f), false),
            ("bollards", new Vector3(14f, .1f, -2.4f), new Vector3(11.6f, 1.5f, -1.4f), new Vector3(15f, .7f, -5f), false),
            ("overview_street", new Vector3(-27f, .2f, 3f), new Vector3(-42f, 11f, -12f), new Vector3(0f, 7.5f, 11f), false),
            ("overview_east", new Vector3(30f, .2f, 3f), new Vector3(8f, 11f, -12f), new Vector3(40f, 7.5f, 11f), false)
        };

        /// <summary>The nine holds of the rooftop route, from 15 m away on the side the orangutan comes from.</summary>
        static readonly (string name, Vector3 at, Vector3 from)[] Far =
        {
            ("beam_books", new Vector3(-25f, 8.25f, 6.9f), new Vector3(-1f, -.2f, -.35f)), ("roof_books", new Vector3(-17.5f, 11.7f, 12f), new Vector3(-1f, 0f, -.4f)),
            ("alley_west", new Vector3(-10.5f, 11.6f, 12.6f), new Vector3(-1f, .06f, -.5f)), ("pergola_0", new Vector3(-2.2f, 11.35f, 13f), new Vector3(-1f, .02f, -.5f)),
            ("roof_bakery_0", new Vector3(13f, 12.5f, 12.4f), new Vector3(-1f, .02f, -.4f)), ("alley_east", new Vector3(28.5f, 11.7f, 11f), new Vector3(-1f, .08f, -.4f)),
            ("roof_boathouse", new Vector3(36.5f, 11f, 10.6f), new Vector3(-1f, .08f, -.4f)), ("hoist", new Vector3(44.5f, 8.2f, 4.4f), new Vector3(-1f, -.1f, -.5f)),
            ("crane", new Vector3(85f, 6.1f, 4f), new Vector3(-1f, -.2f, -.3f))
        };

        [TearDown]
        public void Restore() => Time.captureFramerate = 0;

        [UnityTest, Timeout(600000)]
        public IEnumerator Spots()
        {
            yield return StyleCapture.Load();
            var game = SandboxGame.Instance;
            foreach (var v in Views)
            {
                game.Ape.Teleport(v.ape);
                yield return StyleCapture.Wait(.6f);
                StyleCapture.Frame(v.eye, v.at, 60f);
                yield return null;
                StyleCapture.Shot(v.name + "_day", 1280, 720, false);
                if (!v.dusk) continue;
                game.Day.Hold(Dusk);
                yield return null;
                yield return null;
                StyleCapture.Shot(v.name + "_20h", 1280, 720, false);
                game.Day.Hold(game.Day.Config.StartHour);
                yield return null;
            }
            game.Ape.Teleport(new Vector3(-57f, .2f, 0f));
            foreach (var (name, at, from) in Far)
            {
                StyleCapture.Frame(at + from.normalized * 15f, at, 40f);
                yield return null;
                StyleCapture.Shot("far15_" + name, 960, 540, false);
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Cost()
        {
            yield return StyleCapture.Load();
            var game = SandboxGame.Instance;
            game.Ape.Teleport(new Vector3(-57.2f, .1f, -.3f));
            yield return StyleCapture.Wait(1f);
            for (int round = 0; round < 3; round++)
            {
                foreach (float hour in new[] { game.Day.Config.StartHour, Dusk })
                {
                    game.Day.Hold(hour);
                    foreach (string view in new[] { "View_Street", "View_Rooftop" })
                    {
                        StyleCapture.Frame(view);
                        yield return null;
                        yield return null;
                        StyleCapture.Cost(view + " " + hour.ToString(System.Globalization.CultureInfo.InvariantCulture) + "h");
                    }
                }
            }
        }
    }
}
