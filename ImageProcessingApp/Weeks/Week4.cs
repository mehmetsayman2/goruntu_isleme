using ImageProcessingApp.Core;
using ImageProcessingApp.Weeks.Week4;

namespace ImageProcessingApp.Weeks;

/// <summary>Hafta 4 ödevleri (ES_ImageProcessing_W4, slayt 45): perspektif düzeltme.</summary>
public sealed class Week4Assignments : IWeek
{
    public string Title => "Hafta 4";

    public IReadOnlyList<Assignment> Assignments { get; } = new List<Assignment>
    {
        Assignment.Interactive("Ödev 1 - Perspektif alanını fare ile seçip düzeltme",
            "1-2-3-4 ve a-b-c-d noktaları fare ile seçilir; 8x8 sistem Gauss-Jordan ile çözülür; alias boşlukları 9 pikselin ortalaması ile doldurulur.",
            host => new PerspectiveForm(host.InputImage)),
    };
}
