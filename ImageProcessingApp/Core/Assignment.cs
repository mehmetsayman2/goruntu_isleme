namespace ImageProcessingApp.Core;

/// <summary>Ödev çalışırken ana pencereden ihtiyaç duyulan hizmetler.</summary>
public interface IAppHost
{
    /// <summary>Kullanıcının açtığı resim (yoksa örnek resim).</summary>
    RgbImage InputImage { get; }

    /// <summary>Kullanıcıdan sayı ister. İptal edilirse null döner.</summary>
    int? AskNumber(string title, string label, int defaultValue, int min, int max);
}

/// <summary>
/// Menüde bir satır olarak görünen tek bir ödev.
/// İki türü vardır: sonuç resimleri üreten (Run) ve kendi penceresini açan etkileşimli (OpenForm).
/// </summary>
public sealed class Assignment
{
    public string Name { get; }
    public string Description { get; }
    public Func<IAppHost, List<ImageResult>> Run { get; }

    public Assignment(string name, string description, Func<IAppHost, List<ImageResult>> run)
    {
        Name = name;
        Description = description;
        Run = run;
    }

#if !NO_WINFORMS
    public Func<IAppHost, Form> OpenForm { get; private init; }

    /// <summary>Sürgü, fare vb. ile çalışan, kendi penceresini açan ödev.</summary>
    public static Assignment Interactive(string name, string description, Func<IAppHost, Form> openForm)
        => new(name, description, null) { OpenForm = openForm };
#endif
}

/// <summary>Bir haftanın ödevleri. Her hafta yeni bir sınıf olarak eklenir.</summary>
public interface IWeek
{
    string Title { get; }
    IReadOnlyList<Assignment> Assignments { get; }
}
