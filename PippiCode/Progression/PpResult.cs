using MegaCrit.Sts2.Core.Rooms;

namespace Pippi.PippiCode.Progression;

internal readonly record struct PpResult(string Grade, int Points)
{
    private static readonly string[] Grades = ["SS", "S", "A", "B", "C", "D"];
    private static readonly int[] MonsterPoints = [150, 60, 40, 25, 15, 10];
    private static readonly int[] ElitePoints = [300, 120, 80, 50, 30, 20];
    private static readonly int[] BossPoints = [1000, 600, 300, 200, 120, 80];

    public static PpResult FromVictory(RoomType roomType, int turns, int healthLost)
    {
        int rank = healthLost switch
        {
            0 when turns <= 5 => 0,
            0 => 1,
            < 10 => 2,
            < 20 => 3,
            < 30 => 4,
            _ => 5
        };
        int points = roomType switch
        {
            RoomType.Monster => MonsterPoints[rank],
            RoomType.Elite => ElitePoints[rank],
            RoomType.Boss => BossPoints[rank],
            _ => 0
        };
        return new PpResult(Grades[rank], points);
    }
}
