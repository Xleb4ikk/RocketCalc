using System.Windows.Forms;
using RocketCalc.Core;
using RocketCalc.Data;

namespace RocketCalc.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Файл базы лежит рядом с программой. Если его нет, он создаётся и заполняется.
        string dbPath = Path.Combine(AppContext.BaseDirectory, "reference.db");
        DatabaseInitializer.EnsureCreated(dbPath);

        // Собираем части программы вместе: форма работает только с интерфейсами
        IReferenceRepository repository = new SqliteReferenceRepository(dbPath);
        IRocketCalculator calculator = new RocketCalculator();

        Application.Run(new MainForm(repository, calculator));
    }
}
