# Как собрать DDClip 0.29 Rust

**Русский** · [English](TECHNICAL.en.md) · [Главная](../README.md) · [Изменения](../CHANGELOG.md)

На Windows 11 x64 установи стабильный Rust MSVC и Visual Studio Build Tools с компонентами для разработки классических приложений на C++ и Windows SDK. Для запуска нужны WebView2 Runtime и видеокарта NVIDIA с H.264 NVENC.

Отдельно распакуй [DDClip.zip](https://github.com/gddlsd/DDClip/releases/download/v0.29/DDClip.zip). В PowerShell из корня репозитория укажи путь к папке с ffmpeg.exe.

```powershell
.\build.ps1 -Runtime 'C:\Downloads\DDClip' -Test
.\build\DDClip\DDClip.exe
```

Скрипт собирает EXE из исходников с Cargo.lock и копирует из распакованной папки FFmpeg, шрифты, звук, графику и файлы лицензий. Чтобы пропустить тесты, убери `-Test`. Для сборки только EXE выполни `cargo build --release --locked`. [Версия на C#](https://github.com/gddlsd/DDClip/tree/v0.25) осталась в архиве. Cargo игнорирует старый DDClip.cs.

## Как всё устроено

- [main.rs](../src/main.rs) управляет событиями Tao и окнами Wry. Интерфейс на HTML, CSS и JavaScript лежит в [ui.html](../src/ui.html). За интеграцию с Windows отвечает [native.rs](../src/native.rs).
- [engine.rs](../src/engine.rs) управляет захватом. FFmpeg использует DXGI Desktop Duplication, запасной вариант GDI и кодировщик H.264 NVENC. Повтор и ручная запись используют общий поток из секундных TS-фрагментов.
- [audio.rs](../src/audio.rs) захватывает звук Windows и микрофона через CPAL/WASAPI. В [media.rs](../src/media.rs) собраны операции с медиафайлами. В оригинале две дорожки AAC. Экспорт Mix сводит их в одну стереодорожку AAC 48 кГц, 192 кбит/с. При выключенном микрофоне на второй дорожке тишина.
- Настройки и диагностика хранятся в `%LOCALAPPDATA%\DDClipRust`. Запись автозапуска называется DDClipRust. Ключ `--tray` запускает программу в трее. Перед отправкой проверь логи на личные данные.
