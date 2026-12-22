using ImageProcessingApp.Core;

namespace ImageProcessingApp.Weeks;

/// <summary>Programdaki bütün haftalar. Yeni hafta eklemek için bu listeye bir satır eklemek yeterli.</summary>
public static class WeekCatalog
{
    public static readonly IWeek[] Weeks =
    {
        new Week1(),
        new Week2Assignments(),
        new Week3Assignments(),
        new Week4Assignments(),
        new Week5Assignments(),
        new Week6Assignments(),
        new Week7Assignments(),
        new Week8Assignments(),
        new Week9Assignments(),
        new Week10Assignments(),
        new Week11Assignments(),
    };
}
