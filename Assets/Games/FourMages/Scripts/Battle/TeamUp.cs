using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The meter that fills when friends finish each other's marks, and the circle on the floor that a player puts
    /// down when it is full. Everybody casts one element into the circle, and together they make one big spell.
    /// </summary>
    public sealed class TeamUp
    {
        private readonly TeamUpSettings settings;
        private readonly Mage[] mages;
        private readonly bool[] hasJoined = new bool[Battle.PartySize];
        private readonly bool[] hasElement = new bool[Battle.PartySize];
        private readonly Element[] elements = new Element[Battle.PartySize];
        private float points;
        private float slowSeconds;

        public TeamUp(in TeamUpSettings settings, Mage[] mages)
        {
            this.settings = settings;
            this.mages = mages;
        }

        /// <summary>0 to <see cref="Steps"/>, in whole steps.</summary>
        public int Filled => Mathf.FloorToInt(points + 0.001f);
        public int Steps => settings.Steps;
        public bool IsFull => settings.Steps > 0 && Filled >= settings.Steps;
        public bool IsOpen => RemainingSeconds > 0f;
        public float RemainingSeconds { get; private set; }

        /// <summary>What is left of the time to join, 1 to 0.</summary>
        public float RemainingShare => settings.JoinSeconds > 0f ? Mathf.Clamp01(RemainingSeconds / settings.JoinSeconds) : 0f;
        public Vector2 Place { get; private set; }
        public float Radius => settings.Radius;

        /// <summary>Who put the circle down.</summary>
        public int CallerSlot { get; private set; }

        /// <summary>The fight goes this much slower for a moment when the big spell comes. 1 is normal.</summary>
        public float Speed => slowSeconds > 0f ? settings.SlowSpeed : 1f;

        public bool HasJoined(int slot) => hasJoined[slot];

        /// <summary>What this one put in. Nothing for a warrior without magic in the weapon.</summary>
        public Element? ElementOf(int slot) => hasJoined[slot] && hasElement[slot] ? elements[slot] : (Element?)null;

        /// <param name="share">1 is one step.</param>
        public void Fill(float share)
        {
            if (!IsOpen)
            {
                points = Mathf.Min(settings.Steps, points + share);
            }
        }

        /// <summary>False when the meter is not full, or when there is a circle already.</summary>
        public bool TryOpen(Mage caller, Vector2 place)
        {
            if (!IsFull || IsOpen)
            {
                return false;
            }
            Place = place;
            CallerSlot = caller.Slot;
            RemainingSeconds = settings.JoinSeconds;
            System.Array.Clear(hasJoined, 0, hasJoined.Length);
            System.Array.Clear(hasElement, 0, hasElement.Length);
            return true;
        }

        /// <summary>Whether a cast of this one now goes into the circle: it has to aim at it or over it, or stand in it.</summary>
        public bool IsAimedAt(Mage mage)
        {
            Vector2 toPlace = Place - mage.Position;
            if (!IsOpen || hasJoined[mage.Slot])
            {
                return false;
            }
            if (toPlace.magnitude <= settings.Radius || (mage.AimPoint - Place).magnitude <= settings.Radius)
            {
                return true;
            }
            float along = Vector2.Dot(toPlace, mage.Facing);
            return along > 0f && (toPlace - mage.Facing * along).magnitude <= settings.Radius;
        }

        /// <summary>The last typed element of a mage goes in, or the magic in the weapon of a warrior.</summary>
        public void Join(Mage mage)
        {
            Element? element = mage.Warrior != null
                ? mage.Warrior.Charge
                : mage.RuneCount > 0 ? mage.RuneAt(mage.RuneCount - 1) : (Element?)null;
            hasJoined[mage.Slot] = true;
            hasElement[mage.Slot] = element.HasValue;
            elements[mage.Slot] = element ?? default;
            mage.Warrior?.UseHit();
        }

        /// <summary>Whether the computer should put something in now. It waits a moment and leaves room for players.</summary>
        public bool WantsHelp(Mage mage, Element favourite, out Element element)
        {
            element = favourite;
            if (!IsOpen || mage.IsHuman || hasJoined[mage.Slot] || settings.JoinSeconds - RemainingSeconds < settings.AiWaitSeconds)
            {
                return false;
            }
            int players = 0;
            foreach (Mage each in mages)
            {
                players += each.IsHuman && !each.IsDown && !hasJoined[each.Slot] && each.Warrior == null ? 1 : 0;
            }
            if (mage.Warrior != null)
            {
                return true;
            }
            int different = CountElements();
            if (different >= RecipeRules.LongestRecipe || (different + players >= RecipeRules.LongestRecipe && RemainingSeconds > settings.AiLastSeconds))
            {
                return false;
            }
            for (int i = 0; i < 4 && Has(element); i++)
            {
                element = (Element)(((int)favourite + i) % 4);
            }
            return true;
        }

        /// <summary>True when everybody is in or the time is over, and there is something to cast.</summary>
        public bool Tick(float deltaSeconds, out SpellRecipe recipe)
        {
            recipe = default;
            slowSeconds -= deltaSeconds;
            if (!IsOpen)
            {
                return false;
            }
            RemainingSeconds -= deltaSeconds;
            if (IsOpen && IsSomebodyMissing())
            {
                return false;
            }
            RemainingSeconds = 0f;
            if (!TryMake(out recipe))
            {
                // Nobody came. The meter stays full
                return false;
            }
            points = 0f;
            slowSeconds = settings.SlowSeconds;
            return true;
        }

        public float SizeShare()
        {
            float share = settings.SizeShare;
            foreach (Mage mage in mages)
            {
                share *= mage.Warrior != null && hasJoined[mage.Slot] && !hasElement[mage.Slot] ? settings.WarriorSizeShare : 1f;
            }
            return share;
        }

        /// <summary>The circle does not come along to another room. What is in the meter does.</summary>
        public void Close()
        {
            RemainingSeconds = 0f;
            slowSeconds = 0f;
        }

        private bool IsSomebodyMissing()
        {
            bool isComplete = CountElements() >= RecipeRules.LongestRecipe;
            foreach (Mage mage in mages)
            {
                if (!mage.IsDown && !hasJoined[mage.Slot] && (mage.IsHuman || !isComplete))
                {
                    return true;
                }
            }
            return false;
        }

        private bool Has(Element element)
        {
            for (int i = 0; i < elements.Length; i++)
            {
                if (hasElement[i] && elements[i] == element)
                {
                    return true;
                }
            }
            return false;
        }

        private int CountElements()
        {
            int count = 0;
            for (int i = 0; i < 4; i++)
            {
                count += Has((Element)i) ? 1 : 0;
            }
            return count;
        }

        /// <summary>One element makes its largest spell. Of four different ones the last does not count.</summary>
        private bool TryMake(out SpellRecipe recipe)
        {
            int count = 0;
            Element first = default;
            Element second = default;
            Element third = default;
            for (int i = 0; i < elements.Length; i++)
            {
                bool isNew = hasElement[i] && (count == 0 || elements[i] != first) && (count < 2 || elements[i] != second);
                if (!isNew || count == RecipeRules.LongestRecipe)
                {
                    continue;
                }
                third = count == 2 ? elements[i] : third;
                second = count == 1 ? elements[i] : second;
                first = count == 0 ? elements[i] : first;
                count++;
            }
            recipe = count switch
            {
                1 => RecipeRules.Combine(first, first, first),
                2 => new SpellRecipe(RecipeRules.Combine(first, second), false),
                3 => RecipeRules.Combine(first, second, third),
                _ => default
            };
            return count > 0;
        }
    }
}
