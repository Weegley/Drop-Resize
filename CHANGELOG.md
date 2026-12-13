## v1.3.1

### What's new

- **Portable** now restores the window position, size and maximized state after an update in the same folder.
- **Installed copies** now update silently when you click **Install** and restart automatically after a successful update.

If you're updating from 1.3.0.22, you'll still see the setup wizard once. Silent updates start with the next update from 1.3.1.

### Что нового

- **Portable** теперь сохраняет положение и размер окна при обновлении в той же папке. Если окно было развёрнуто, оно снова откроется развёрнутым.
- **Установленная версия** после нажатия «Установить» обновляется в тихом режиме и автоматически запускается после успешного обновления.

При переходе с 1.3.0.22 мастер установки появится ещё один раз. Начиная с 1.3.1 следующие обновления будут проходить в тихом режиме.

## v1.3.0

### What's new

- **Windows installer.** Install Drop&Resize for your account without administrator rights. Choose a folder, get a Start menu shortcut and optionally add a desktop shortcut. Uninstalling keeps your profiles and settings.
- **Portable mode.** Keep using `DropResize-Windows.zip` or choose **Unpack portable** in `DropResize-Setup.exe`. Both downloads contain the same application. Portable extraction creates no shortcuts or uninstall entry.
- **Russian interface.** Drop&Resize automatically uses Russian when the Windows display language is Russian. Other languages use English. Custom profile names stay unchanged.
- **Update preview.** Open **Changelog** in the main window to see changes since your current version, including skipped releases. You can start the update from the same window.
- **Updates preserve your installation type.** Installed copies verify the installer and update through Setup. Portable copies continue to update through the ZIP. Save your resized files before updating.

### Что нового

- **Установщик для Windows.** Приложение можно установить без прав администратора. Выберите папку и при желании добавьте ярлык на рабочий стол. Ярлык в меню «Пуск» создаётся автоматически. При удалении программы профили и настройки сохраняются.
- **Portable.** Распакуйте ZIP или выберите «Распаковать portable» в установщике. В обоих вариантах один и тот же EXE. Распаковка не создаёт ярлыков и записи в списке установленных приложений.
- **Русский интерфейс.** Если язык интерфейса Windows русский, программа запускается на русском. В остальных случаях используется английский. Пользовательские названия профилей сохраняются.
- **Список изменений.** В главном окне можно посмотреть изменения с вашей версии, включая пропущенные выпуски, и сразу запустить обновление.
- **Обновления.** Установленная копия проверяет установщик и обновляется через него. Portable по-прежнему обновляется через ZIP. Перед обновлением сохраните готовые файлы.

## v1.2.2.21

### Changes

- Open resized files in the default application by double-clicking any card area or pressing Enter on the current card.
- Report missing files and viewer launch errors in the status bar; keep Enter available to sidebar controls.
- Remove empty `updates` and `DropResize` parent folders after update cleanup while preserving active downloads and other data.
- Repeat startup cleanup after older update helpers finish, covering the first upgrade from the previous release.
- Expand regression coverage to 39 groups, including card opening and concurrent parent-folder cleanup.

## v1.2.1

### Changes

- Select card ranges with Shift-click and Shift-arrow keys, with Ctrl+Shift for additive selection.
- Clear large result lists in one layout batch and delete old temporary outputs without blocking the UI thread.
- Remove update ZIPs and extracted files after installation, cancellation, or failure; clean leftovers from the old updater on first launch.
- Isolate concurrent update downloads and retry cleanup when a file is briefly locked.
- Release card previews and owned fonts when cards are removed.
- Expand regression coverage to 35 groups, including 1000-card lists and real updater installation/restart tests.

## v1.2.0

### Changes

- Resize images in independent worker processes, with concurrency limited by CPU count and available memory.
- Avoid copying full-size input bitmaps and keep small previews instead of full output images in result cards.
- Stream completed results to the UI and coalesce progress updates.
- Prevent parallel output filename collisions and wait for workers when canceling a batch.
- Simplify image processing, worker transport, preview ownership, and embedded executable caching.
- Add image, protocol, cancellation, packaging, and architecture regression checks before publishing releases.
- Publish the exact tested commit, verify the executable version, and package only the application and license.

## v1.1.0.18

### Changes

- Added Auto Update feature
- Added arrows navigation on cards
- Added deleting of cards by del.
- Updated update dialog
- New versioning scheme
- Updated Workflow
- Refactor changelog generation in workflow


## v1.0.0.5

### Changes

- Add navigation within cards by arrow keys and deleting them wit del button
- Update README with more screenshots
- Update copyright year and name in LICENSE.txt

## v1.0.0.4

### Changes

- update version
- UI fix for clear exit

## v1.0.0.3

### Changes

- Added removal of working folder in %TEMP%
- Update README.md
- Update CHANGELOG with new updates checking
- docs: update changelog [bot]
- Remove v1.0.0.2 changelog entries

## v1.0.0.2

### Changes

- Test release to check workflow
- docs: update changelog [bot]
- Update workflow to auto generate/update Changelog and update README
- Added updates checking

## v1.0.0.1

### Settings and profiles location

- Updated settings and profiles storage location to `%PROGRAMDATA%`.

## v1.0.0.0

### Initial release

- Added the first public Drop&Resize release.
