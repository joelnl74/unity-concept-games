using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One mage: where it stands, what it has typed and how it is doing.</summary>
    public sealed class Mage
    {
        private readonly MageSettings settings;
        private Vector2 dodgeDirection;
        private float castingSeconds;
        private float dodgingSeconds;
        private float dodgeWaitSeconds;

        public Mage(int slot, bool isHuman, in MageSettings settings, Vector2 position)
        {
            this.settings = settings;
            Slot = slot;
            IsHuman = isHuman;
            Position = position;
            PreviousPosition = position;
            AimPoint = position + Vector2.up;
            Health = settings.Health;
        }

        public int Slot { get; }
        public bool IsHuman { get; }
        public Vector2 Position { get; private set; }
        public Vector2 PreviousPosition { get; private set; }
        public Vector2 AimPoint { get; private set; }
        public float Health { get; private set; }
        public float HealthShare => Health / settings.Health;
        public bool IsDown { get; private set; }
        public float RevivedSeconds { get; private set; }
        public float RevivedShare => RevivedSeconds / settings.ReviveSeconds;
        public bool IsDodging => dodgingSeconds > 0f;
        public bool CanDodge => !IsDown && dodgeWaitSeconds <= 0f;
        public bool IsCasting => castingSeconds > 0f;
        public bool CanCast => !IsDown && !IsCasting && !IsDodging;

        /// <summary>Stands in steam, so enemies cannot find this mage.</summary>
        public bool IsHidden { get; set; }

        /// <summary>How many elements are typed: 0, 1 or 2.</summary>
        public int RuneCount { get; private set; }
        public Element FirstRune { get; private set; }
        public Element SecondRune { get; private set; }

        /// <summary>A third element pushes the first one out, so there is always a way to correct yourself.</summary>
        public void Type(Element element)
        {
            if (IsDown)
            {
                return;
            }
            if (RuneCount == 2)
            {
                FirstRune = SecondRune;
                RuneCount = 1;
            }
            if (RuneCount == 0)
            {
                FirstRune = element;
            }
            else
            {
                SecondRune = element;
            }
            RuneCount++;
        }

        /// <summary>The spell that the typed elements make. False when nothing is typed.</summary>
        public bool TryGetSpell(out SpellKind spell)
        {
            spell = RuneCount == 2 ? RecipeRules.Combine(FirstRune, SecondRune) : RecipeRules.Single(FirstRune);
            return RuneCount > 0;
        }

        public void BeginCast()
        {
            RuneCount = 0;
            castingSeconds = settings.CastSeconds;
        }

        public void Move(in MageCommand command, Vector2 arenaHalfSize, float deltaSeconds)
        {
            PreviousPosition = Position;
            castingSeconds -= deltaSeconds;
            dodgingSeconds -= deltaSeconds;
            dodgeWaitSeconds -= deltaSeconds;
            if (IsDown)
            {
                return;
            }
            AimPoint = command.AimPoint;
            Vector2 direction = Vector2.ClampMagnitude(command.Move, 1f);
            if (command.Dodge && CanDodge)
            {
                BeginDodge(direction);
            }
            Vector2 velocity = IsDodging ? dodgeDirection * settings.DodgeSpeed : direction * WalkingSpeed();
            Vector2 limit = arenaHalfSize - Vector2.one * settings.Radius;
            Vector2 next = Position + velocity * deltaSeconds;
            Position = new Vector2(Mathf.Clamp(next.x, -limit.x, limit.x), Mathf.Clamp(next.y, -limit.y, limit.y));
        }

        /// <summary>True when the hit landed. A dodging mage is never hit.</summary>
        public bool TryHurt(float damage)
        {
            if (IsDown || IsDodging)
            {
                return false;
            }
            Health = Mathf.Max(0f, Health - damage);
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
        public bool TickRevive(bool hasFriendNear, float deltaSeconds)
        {
            RevivedSeconds = Mathf.Max(0f, RevivedSeconds + (hasFriendNear ? deltaSeconds : -deltaSeconds));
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

        private float WalkingSpeed() => settings.Speed * (IsCasting ? settings.CastSpeedShare : 1f);

        private void BeginDodge(Vector2 direction)
        {
            Vector2 toAim = AimPoint - Position;
            dodgeDirection = direction.sqrMagnitude > 0.01f ? direction.normalized : -toAim.normalized;
            dodgingSeconds = settings.DodgeSeconds;
            dodgeWaitSeconds = settings.DodgeWaitSeconds;
        }
    }
}
