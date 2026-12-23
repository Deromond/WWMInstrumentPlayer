# WWM Instrument Player • Windows x64

У правилах Where Winds Meet макроси згадано серед порушень. Можливе блокування акаунта.
https://www.wherewindsmeetgame.com/news/official/BanReport.html

Завантаж [WWMInstrumentPlayer.exe](https://github.com/Deromond/WWMInstrumentPlayer/releases/latest/download/WWMInstrumentPlayer.exe) і запусти. .NET уже всередині. Під час запуску компоненти розпаковуються у тимчасовий каталог Windows.
Add MIDI → вибери .mid або .midi → Preview MIDI. Перегляд показує перші 500 нот без надсилання клавіш і без звуку.
[Scale.mid](Scale.mid) має показати A S D F G H J Q. Найкраще підходить одна мелодійна доріжка.
Програма пропускає канал 10 (ударні GM), переносить ноти октавами до 48–83 і розкладає акорди на послідовні натискання.
Hold (ms) визначає тривалість натискання незалежно від довжини ноти в MIDI.

Play надсилає клавіші у вікно з точною назвою Where Winds Meet. Спочатку відкрий інструмент з розкладкою на 36 нот (Shift/Ctrl).
Програма не визначає, чи відкрито інструмент. Play From Selected запускає решту списку.
Зупинка Ctrl+Alt+F11. Якщо комбінація недоступна, перемкни вікно перед наступною нотою.
Збірка з коду — dotnet build WWMInstrumentPlayer.sln (Windows, .NET 10 SDK).

Автономна збірка

`dotnet publish WWMInstrumentPlayer.WinForms -c Release -r win-x64 -o publish`
