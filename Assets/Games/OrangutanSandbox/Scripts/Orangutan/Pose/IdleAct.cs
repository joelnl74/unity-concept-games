namespace OrangutanSandbox
{
    /// <summary>Something the orangutan does by itself while it stands still. Only for the eye: any input ends it.</summary>
    public enum IdleAct
    {
        None,
        /// <summary>Up on two feet, a hand at its head.</summary>
        Scratch,
        /// <summary>Up on two feet, a hand over its eyes, looking from left to right.</summary>
        LookOut,
        /// <summary>Up on two feet, both arms high, head back.</summary>
        Stretch,
        /// <summary>Sits down and rubs its belly. Only after a long wait.</summary>
        Sit,
        /// <summary>On all fours, shakes its fur like a wet dog. Also after a hard landing.</summary>
        Shake,
        /// <summary>On three limbs, scratches its ribs.</summary>
        ScratchSide,
        /// <summary>On all fours, nose to the ground. Also when there is food in front of it.</summary>
        Sniff,
        /// <summary>Greets somebody who is near.</summary>
        Wave,
        /// <summary>Hops up and down with both arms in the air when somebody falls over.</summary>
        Cheer,
        /// <summary>Bats at a gull that flies up.</summary>
        Swat,
        /// <summary>Drinks the can in its hand. Never by itself: see OrangutanPose.Drink, and OrangutanPose.Lounge for the beach chair.</summary>
        Drink,
    }
}
