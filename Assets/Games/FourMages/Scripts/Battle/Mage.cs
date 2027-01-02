using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One mage: where it stands, what it has typed and how it is doing.</summary>
    public sealed class Mage
    {
        private MageSettings settings;
        private readonly Element[] runes = new Element[RecipeRules.LongestRecipe];
        private Vector2 dodgeDirection;
        private readonly float firstCastSeconds;
        private readonly HeroProgress progress;
        private readonly float levelShare;
        private float castingSeconds;
        private float castLength;
        private float dodgingSeconds;
        private float dodgeWaitSeconds;
        private float safeSeconds;

        /// <summary>Until the same hidden spell works again, one for each.</summary>
        private readonly float[] restingSeconds = new float[HiddenRecipes.Count];

        /// <param name="warrior">Only for a warrior.</param>
        public Mage(int slot, bool isHuman, in HeroSettings hero, Vector2 position, WarriorStance warrior = null)
        {
            Warrior = warrior;
            firstCastSeconds = hero.Numbers.CastSeconds;
            settings = hero.Numbers;
            progress = hero.Progress;
            levelShare = hero.DamageShare;
            Class = hero.Class;
            Slot = slot;
            IsHuman = isHuman;
            Position = position;
            PreviousPosition = position;
            AimPoint = position + Vector2.up;
            Health = settings.Health;
        }

        /// <summary>For the rest of the run. More health also heals by as much.</summary>
        public void Improve(in BoonSettings boon)
        {
            float before = settings.Health;
            settings = BoonRules.Improve(settings, boon);
            Health += IsDown ? 0f : settings.Health - before;
            Boons.Add(boon);
            if (boon.kind == BoonKind.ThirstyBlade)
            {
                Warrior?.AddHits(Mathf.RoundToInt(boon.amount));
            }
        }

        /// <summary>What this hero chose in this run.</summary>
        public HeroBoons Boons { get; } = new HeroBoons();

        public HeroClass Class { get; }

        /// <summary>1 is plain. The level and being close to a friend change it.</summary>
        public float DamageShare => levelShare * CloseShare;

        /// <summary>What an upgrade makes of being close to a friend or far away. 1 without it.</summary>
        public float CloseShare { get; set; } = 1f;

        /// <summary>The weapons of a warrior. Null for a mage.</summary>
        public WarriorStance Warrior { get; }
        public int Slot { get; }

        /// <summary>False while the computer plays this mage. It changes when somebody joins or leaves.</summary>
        public bool IsHuman { get; set; }
        public float Radius => settings.Radius;
        public Vector2 Position { get; private set; }
        public Vector2 PreviousPosition { get; private set; }
        public Vector2 AimPoint { get; private set; }
        public float Health { get; private set; }
        public float HealthShare => Health / settings.Health;
        public bool IsDown { get; private set; }
        public float RevivedSeconds { get; private set; }
        public float RevivedShare => RevivedSeconds / settings.ReviveSeconds;
        public bool IsDodging => dodgingSeconds > 0f;
        /// <summary>Was set down here and cannot be hurt yet. Longer than the moment after a hit.</summary>
        public bool IsSafe => !IsDown && safeSeconds > settings.HurtSafeSeconds;
        public bool CanDodge => !IsDown && dodgeWaitSeconds <= 0f;
        public bool IsCasting => castingSeconds > 0f;

        /// <summary>How far the cast is, 0 to 1.</summary>
        public float CastShare => 1f - (castLength > 0f ? Mathf.Clamp01(castingSeconds / castLength) : 0f);
        /// <summary>Seconds since the cast or the move began. Only while there is one.</summary>
        public float CastElapsed => castLength - castingSeconds;

        /// <summary>Toward the aim, one metre long.</summary>
        public Vector2 Facing
        {
            get
            {
                Vector2 toAim = AimPoint - Position;
                return toAim.sqrMagnitude > 0.0001f ? toAim.normalized : Vector2.up;
            }
        }

        public bool IsGuarding => Warrior != null && !IsDown && Warrior.IsGuarding;

        /// <summary>The last hit went into the shield.</summary>
        public bool HasBlocked { get; private set; }

        public bool CanCast => !IsDown && !IsCasting && !IsDodging;

        /// <summary>Stands in steam, so enemies cannot find this mage.</summary>
        public bool IsHidden { get; set; }

        /// <summary>The element this mage says it will use, so that its friends can plan. Empty for a player.</summary>
        public Element? Attuned { get; private set; }

        /// <summary>How many elements are typed, 0 to 3.</summary>
        public int RuneCount { get; private set; }

        public bool Has(Talent talent) => progress.Has(talent);

        /// <summary>The first run with this class.</summary>
        public bool IsNew => progress.IsNew;

        public Element RuneAt(int index) => runes[index];

        /// <summary>True when every typed element is this one. Also true when nothing is typed.</summary>
        public bool HasTypedOnly(Element element)
        {
            for (int i = 0; i < RuneCount; i++)
            {
                if (runes[i] != element)
                {
                    return false;
                }
            }
            return true;
        }

        public bool HasTyped(Element element)
        {
            for (int i = 0; i < RuneCount; i++)
            {
                if (runes[i] == element)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A fourth element pushes the first one out, so there is always a way to correct yourself.</summary>
        public void Type(Element element)
        {
            if (IsDown)
            {
                return;
            }
            int longest = Warrior == null ? runes.Length : WeaponRules.LongestMove;
            if (RuneCount == longest)
            {
                for (int i = 1; i < longest; i++)
                {
                    runes[i - 1] = runes[i];
                }
                RuneCount--;
            }
            runes[RuneCount] = element;
            RuneCount++;
        }

        /// <summary>The spell that the typed elements make. False when nothing is typed.</summary>
        public bool TryGetSpell(out SpellRecipe recipe)
        {
            if (Warrior != null)
            {
                recipe = default;
                return false;
            }
            recipe = RuneCount switch
            {
                3 => Settle(RecipeRules.Typed(runes[0], runes[1], runes[2])),
                2 => new SpellRecipe(RecipeRules.Combine(runes[0], runes[1]), false),
                1 => new SpellRecipe(RecipeRules.Single(runes[0]), false),
                _ => default
            };
            return RuneCount > 0;
        }

        /// <summary>While a hidden spell rests, the same elements make the plain one.</summary>
        public SpellRecipe Settle(in SpellRecipe recipe)
        {
            return HiddenRecipes.IsHidden(recipe.Spell) && IsResting(recipe.Spell) ? HiddenRecipes.PlainOf(recipe.Spell) : recipe;
        }

        public bool IsResting(SpellKind hidden) => restingSeconds[HiddenRecipes.IndexOf(hidden)] > 0f;

        /// <summary>How long all hidden spells together still rest, seconds. Only to compare two computers.</summary>
        public float RestingSeconds
        {
            get
            {
                float sum = 0f;
                foreach (float seconds in restingSeconds)
                {
                    sum += seconds;
                }
                return sum;
            }
        }

        public void Rest(SpellKind hidden, float seconds) => restingSeconds[HiddenRecipes.IndexOf(hidden)] = seconds;

        /// <param name="extraSeconds">On top of the usual time.</param>
        public void BeginCast(float extraSeconds = 0f)
        {
            RuneCount = 0;
            castLength = settings.CastSeconds + extraSeconds;
            castingSeconds = castLength;
        }

        /// <summary>A move of a weapon. Upgrades for casting make it faster as well.</summary>
        public void BeginMove(float seconds)
        {
            RuneCount = 0;
            castLength = firstCastSeconds > 0f ? seconds * settings.CastSeconds / firstCastSeconds : seconds;
            castingSeconds = castLength;
        }

        /// <summary>The shield is between this warrior and that place.</summary>
        public bool Covers(Vector2 from) => IsGuarding && Warrior.Covers(from - Position, Facing);

        /// <summary>Puts the mage somewhere else at once, in a new room or behind a door.</summary>
        public void Place(Vector2 position)
        {
            Position = position;
            PreviousPosition = position;
            AimPoint = position + Vector2.up;
            dodgingSeconds = 0f;
        }

        public void Move(in MageCommand command, Arena arena, float deltaSeconds)
        {
            PreviousPosition = Position;
            castingSeconds -= deltaSeconds;
            dodgingSeconds -= deltaSeconds;
            dodgeWaitSeconds -= deltaSeconds;
            safeSeconds -= deltaSeconds;
            for (int i = 0; i < restingSeconds.Length; i++)
            {
                restingSeconds[i] = Mathf.Max(0f, restingSeconds[i] - deltaSeconds);
            }
            if (IsDown)
            {
                return;
            }
            AimPoint = command.AimPoint;
            Attuned = command.Attuned;
            Vector2 direction = Vector2.ClampMagnitude(command.Move, 1f);
            if (command.Dodge && CanDodge)
            {
                BeginDodge(direction);
            }
            Vector2 velocity = IsDodging ? dodgeDirection * settings.DodgeSpeed : direction * WalkingSpeed();
            Position = arena.KeepInside(Position + velocity * deltaSeconds, settings.Radius, true);
        }

        /// <summary>Two in one spot look like one. Only the computer steps aside, a player is never pushed.</summary>
        public void GiveRoomTo(Mage other, Arena arena)
        {
            Vector2 away = Position - other.Position;
            float missing = settings.FriendRoom - away.magnitude;
            if (IsHuman || IsDown || other.IsDown || missing <= 0f)
            {
                return;
            }
            Vector2 direction = away.sqrMagnitude > 0.0001f ? away.normalized : (Slot < other.Slot ? Vector2.left : Vector2.right);
            Position = arena.Push(Position, Position + direction * (missing * (other.IsHuman ? 1f : 0.5f)), settings.Radius, true);
        }

        /// <summary>No hit lands for so long.</summary>
        public void KeepSafe(float seconds) => safeSeconds = Mathf.Max(safeSeconds, seconds);

        public void StandStill() => PreviousPosition = Position;

        /// <summary>True when the hit landed. A dodging mage is never hit, and right after a hit there is a moment to get away.</summary>
        public bool TryHurt(float damage) => TryHurt(damage, Position);

        /// <param name="from">Where it comes from, for a shield.</param>
        public bool TryHurt(float damage, Vector2 from)
        {
            if (IsDown || IsDodging || safeSeconds > 0f)
            {
                return false;
            }
            HasBlocked = Covers(from);
            if (HasBlocked)
            {
                Warrior.OnBlocked();
            }
            damage *= (HasBlocked ? Warrior.Guard.damageShare : 1f) * (Warrior?.ToughShare ?? 1f);
            Health = Mathf.Max(0f, Health - damage);
            safeSeconds = settings.HurtSafeSeconds;
            if (Health <= 0f)
            {
                IsDown = true;
                RuneCount = 0;
                RevivedSeconds = 0f;
            }
            return true;
        }

        public void Heal(float share)
        {
            if (!IsDown)
            {
                Health = Mathf.Min(settings.Health, Health + settings.Health * share);
            }
        }

        /// <summary>Counts up while a friend is near and back down while nobody is. True when the mage gets up.</summary>
        /// <param name="helpSpeed">1 for an ordinary friend, more for one who is good at it, 0 when nobody is near.</param>
        public bool TickRevive(float helpSpeed, float deltaSeconds)
        {
            RevivedSeconds = Mathf.Max(0f, RevivedSeconds + (helpSpeed > 0f ? deltaSeconds * helpSpeed : -deltaSeconds));
            if (RevivedSeconds < settings.ReviveSeconds)
            {
                return false;
            }
            StandUp(settings.RevivedHealthShare);
            return true;
        }

        public void StandUp(float healthShare)
        {
            IsDown = false;
            RevivedSeconds = 0f;
            Health = settings.Health * healthShare;
        }

        private float WalkingSpeed() => settings.Speed * (IsCasting ? settings.CastSpeedShare : IsGuarding ? Warrior.Guard.speedShare : 1f);

        private void BeginDodge(Vector2 direction)
        {
            Vector2 toAim = AimPoint - Position;
            dodgeDirection = direction.sqrMagnitude > 0.01f ? direction.normalized : -toAim.normalized;
            dodgingSeconds = settings.DodgeSeconds;
            dodgeWaitSeconds = settings.DodgeWaitSeconds;
        }
    }
}
