using System.Globalization;

namespace DropResize
{
    // Keep both languages in the EXE so portable updates need no satellite DLLs.
    internal static class UiText
    {
        internal static bool Russian => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru";

        internal static string ProfileName(ResizeProfile profile)
        {
            if (!Russian || !profile.IsBuiltIn) return profile.Name;
            // Translate defaults for display only. Renamed profiles keep the user's spelling.
            switch (profile.Name)
            {
                case "Email 1280 JPG 85": return "Почта 1280 JPG 85";
                case "Web 1920 JPG 85": return "Для сайта 1920 JPG 85";
                case "Small 800 JPG 80": return "Малый 800 JPG 80";
                default: return profile.Name;
            }
        }

        internal static string Automatic => Russian ? "Авто" : "Auto";
        internal static string Manual => Russian ? "Вручную" : "Custom";
        internal static string CustomProfile => Russian ? "Свой профиль " : "Custom ";
        internal static string BuiltInProtected => Russian ? "Встроенный профиль можно сбросить, но нельзя удалить." : "Built-in profiles can be reset, but not deleted.";
        internal static string DeleteProfile => Russian ? "Удалить этот профиль?" : "Delete this custom profile?";
        internal static string OnlyBuiltIn => Russian ? "Сбросить можно только встроенный профиль." : "Only built-in profiles can be reset.";
        internal static string MissingSources => Russian ? "Исходные изображения для повторной обработки не найдены." : "No existing source images are available for resize again.";
        internal static string UpdateAvailable => Russian ? "Доступно обновление Drop&Resize " : "Update available: Drop&Resize ";
        internal static string UpdateFailed => Russian ? "Не удалось проверить обновления. " : "Update check failed: ";
        internal static string CancelForUpdate => Russian ? "Прервать обработку и установить обновление?" : "Cancel current processing and install the update now?";
        internal static string Ignored => Russian ? "Файлы из текущей партии пропущены." : "Dropped files from the current output batch were ignored.";
        internal static string Unsupported => Russian ? "Нет изображений поддерживаемых форматов." : "No supported image files were dropped.";
        internal static string CancelForBatch => Russian ? "Прервать обработку и начать новую партию?" : "Cancel current processing and start a new batch?";
        internal static string Canceled => Russian ? "Обработка отменена." : "Processing canceled.";
        internal static string Failed => Russian ? "Ошибка обработки. " : "Processing failed: ";
        internal static string MissingOutput => Russian ? "Готовый файл больше недоступен. " : "Output file is no longer available: ";
        internal static string Opened => Russian ? "Открыт файл " : "Opened ";
        internal static string OpenFailed => Russian ? "Не удалось открыть файл. " : "Could not open file: ";

        internal static string EditBuiltIn => Russian ? "Изменение встроенного профиля" : "Edit Built-in Profile";
        internal static string EditProfile => Russian ? "Изменение профиля" : "Edit Profile";
        internal static string MissingName => Russian ? "Введите название профиля." : "Profile name is required.";

        internal static string Original => Russian ? "Было: " : "Original: ";
        internal static string Input => Russian ? "Было: " : "Input: ";
        internal static string Output => Russian ? "Стало: " : "Output: ";
        internal static string Done => Russian ? "Готово" : "Done";
        internal static string Error => Russian ? "Ошибка: " : "Error: ";
        internal static string Bytes => Russian ? " Б" : " B";
        internal static string Kilobytes => Russian ? " КБ" : " KB";
        internal static string Megabytes => Russian ? " МБ" : " MB";

        internal static string UpdateTitle => Russian ? "Доступно обновление" : "Update Available";
        internal static string SetupPrompt => Russian ? "Сохраните готовые файлы. После нажатия «Установить» программа обновится в тихом режиме и запустится снова." : "Save your resized files. Click Install to update silently and restart Drop&&Resize automatically.";
        internal static string ZipPrompt => Russian ? "Обновите portable-версию сейчас или скачайте ZIP вручную." : "Install the portable update now, or download the ZIP manually.";
        internal static string Repository => Russian ? "Открыть репозиторий на GitHub" : "Open GitHub repository";
        internal static string Changelog => Russian ? "Список изменений" : "Changelog";
        internal static string PartialNotes => Russian ? "Не удалось загрузить историю. Показан только последний выпуск." : "History unavailable. Showing only the latest release.";
        internal static string Checking => Russian ? "Проверка обновлений…" : "Checking for updates…";
        internal static string NoUpdate => Russian ? "Нет доступных обновлений." : "No updates available.";
        internal static string Close => Russian ? "Закрыть" : "Close";
        internal static string NoNotes => Russian ? "Для этой версии нет описания изменений." : "No release notes available for this version.";
        internal static string LinkError => Russian ? "Не удалось открыть ссылку." : "Could not open the link.";
        internal static string Download => Russian ? "Скачать " : "Download ";
        internal static string Install => Russian ? "Установить" : "Install";
        internal static string Later => Russian ? "Позже" : "Later";

        internal static string MissingPackage => Russian ? "В релизе нет пакета для Windows." : "Release does not contain a downloadable Windows package.";
        internal static string Downloading => Russian ? "Скачивание обновления…" : "Downloading update...";
        internal static string PreparingUpdate => Russian ? "Подготовка обновления…" : "Preparing update...";
        internal static string ChangedInstallation => Russian ? "Установка изменилась. Перезапустите Drop&Resize и повторите проверку." : "Installation changed. Restart Drop&Resize and check again.";
        internal static string StartingSetup => Russian ? "Запуск установщика…" : "Starting Setup...";
        internal static string Restarting => Russian ? "Перезапуск для установки обновления…" : "Restarting to apply update...";
        internal static string InvalidHash => Russian ? "Контрольная сумма SHA-256 установщика не совпадает с указанной на GitHub." : "Setup SHA-256 does not match the GitHub release.";
        internal static string InvalidVersion => Russian ? "Версия установщика не совпадает с версией релиза на GitHub." : "Setup version does not match the GitHub release.";
        internal static string NoApplication => Russian ? "В скачанном пакете отсутствует " : "Downloaded package does not contain ";
        internal static string UpdaterFailed => Russian ? "Не удалось запустить программу обновления." : "The update helper could not be started.";

        internal static string InvalidRelease => Russian ? "Некорректная версия релиза на GitHub." : "Invalid GitHub release version.";
        internal static string InvalidUrl => Russian ? "Неожиданный адрес установщика." : "Unexpected installer URL.";

        internal static string WorkerFailed => Russian ? "Не удалось запустить процесс обработки изображений." : "Could not start image worker.";
        internal static string ExtraResults => Russian ? "Процесс обработки вернул лишние результаты." : "Worker returned extra results.";
        internal static string ExitCode => Russian ? "Процесс обработки завершился с кодом " : "Worker exited with code ";
        internal static string MissingResults => Russian ? "Процесс обработки завершился до получения всех результатов." : "Worker exited before returning all image results.";

        internal static string MissingTool => Russian ? "Не найден встроенный файл: " : "Embedded executable was not found: ";

        internal static string Preparing => Russian ? "Подготовка изображений ({0})…" : "Preparing {0} image(s)...";
        internal static string Processing => Russian ? "Изображений — {0}. Процессов — до {1}." : "Processing {0} image(s) with up to {1} worker(s)...";
        internal static string Complete => Russian ? "Готово — {0}, ошибок — {1}. Перетащите выбранные карточки в папку для сохранения." : "Batch complete: {0} done, {1} failed. Drag selected completed cards out to copy resized files.";
        internal static string Processed => Russian ? "Обработано {0} из {1}." : "Processed {0} of {1} image(s).";
        internal static string Starting => Russian ? "Обработано 0 из {0}. Процессов — до {1}." : "Processing 0 of {0} image(s) with up to {1} worker(s)...";
        internal static string Progress => Russian ? "Обработано {0} из {1}…" : "Processing {0} of {1} image(s)...";
        internal static string NewVersion => Russian ? "Доступна версия Drop&&Resize {0}." : "Drop&&Resize {0} is available.";
    }
}
