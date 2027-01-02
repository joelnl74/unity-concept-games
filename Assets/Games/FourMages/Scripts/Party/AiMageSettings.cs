using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The numbers of an AI mage, as its brain uses them.</summary>
    public struct AiMageSettings
    {
        public float TypeSecondsMin;
        public float TypeSecondsMax;
        public float RestSecondsMin;
        public float RestSecondsMax;
        public float AimError;
        public float AnswerSeconds;
        public float StepInSeconds;
        public float FocusMetres;
        public float FocusWeight;
        public int BigSpellCrowd;
        public int HugeSpellCrowd;
        public float CastRange;
        public float FormationDistance;
        public float FriendRoom;
        public float PlayerRoom;
        public float AimLineRoom;
        public float WallRoom;
        public float FleeDistance;
        public int DodgeCrowd;
        public float DodgeReach;
        public float LookAheadMetres;
        public float DecideSeconds;
        public float DangerWeight;
        public float BehindBossWeight;
        /// <summary>To each side, and up from its feet, metres.</summary>
        public Vector2 BehindBossRoom;
        public float ThreatRoom;
        public float ThreatWeight;
        public float ThreatNoticeSeconds;
        public int BossWorth;
        public float WallWeight;
        public float RoomWeight;
        public float AimLineWeight;
        public float PlaceWeight;

        /// <summary>This close to a fallen friend it helps, metres.</summary>
        public float ReviveReach;
        public float ReviveWeight;
        public float FreshMarkSeconds;
        public float SameTargetMetres;
        public float SameTargetShare;

        /// <summary>Charging the weapon of a warrior.</summary>
        public float HelpWaitSeconds;
        public float HelpDistance;
        public float HelpEnemyDistance;
        public float HelpBehind;
        public int HelpRunes;

        /// <summary>A strong spell on something that lies on the floor: this many enemies in it, and it stays this long.</summary>
        public int ReactionCrowd;
        public float ReactionSeconds;

        /// <summary>Playing a warrior.</summary>
        public float WarriorReach;
        public float WarriorGap;
        public float WarriorStrike;
    }
}
