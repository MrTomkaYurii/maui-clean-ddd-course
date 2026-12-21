using GymBooking.Infrastructure.Diagnostics;
using GymBooking.Presentation.Services;

namespace GymBooking.Maui.Services;

/// <summary>Версія з маніфесту пакета. На Android це versionName і versionCode, які збирання бере з .csproj.</summary>
internal sealed class MauiAppVersion : IAppVersion
{
    public string DisplayVersion => AppInfo.Current.VersionString;

    public string Build => AppInfo.Current.BuildString;
}

/// <summary>
/// Надсилання журналу через системне меню «Поділитися»: людина сама обирає пошту чи месенджер
/// і бачить, що саме надсилає. Застосунок не має сервера і нічого не відправляє сам.
/// </summary>
internal sealed class MauiDiagnostics(FileLog log, IAppVersion app) : IDiagnostics
{
    public async Task<bool> ShareLogAsync()
    {
        // Тека кешу: її можна віддати іншому застосунку, і система сама прибере файл згодом.
        var path = Path.Combine(FileSystem.CacheDirectory, "gymbooking-log.txt");
        string[] header =
        [
            $"Запис до спортзалу {app.DisplayVersion} (збірка {app.Build})",
            $"{DeviceInfo.Current.Platform} {DeviceInfo.Current.VersionString}",
            $"Створено {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm} UTC",
        ];
        if (!await Task.Run(() => log.ExportTo(path, header)))
        {
            return false;
        }

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "Журнал помилок",
            File = new ShareFile(path, "text/plain"),
        });
        return true;
    }
}
