using BustWars.Core.Match;

namespace BustWars.Core.Building
{
    /// <summary>
    /// M4: who the defenses with an effect act on (GDD section 9). The door, the slippery floor and the
    /// trampoline only stop or throw the other team; a fan blows on everyone in front of it.
    /// </summary>
    public static class DefenseRules
    {
        public static bool ActsOn(StructureKind kind, Team pieceTeam, Team playerTeam)
        {
            switch (kind)
            {
                case StructureKind.TeamDoor:
                case StructureKind.SlipperyFloor:
                case StructureKind.Trampoline:
                    return pieceTeam != playerTeam;
                case StructureKind.Fan:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Inside a fan's stream: in front of it (along its facing), no further than its range, no wider
        /// than the fan plus the body's radius. Coordinates are in the fan's frame, from the middle of its face.
        /// </summary>
        public static bool InFanStream(float alongM, float acrossM, float rangeM, float halfWidthM) =>
            alongM >= 0f && alongM <= rangeM && System.Math.Abs(acrossM) <= halfWidthM;
    }
}
