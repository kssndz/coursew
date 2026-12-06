# Сплайни та ряди Фур'є — .NET MAUI (iOS + Windows)

Курсова робота: «Розробка кросплатформного додатку для операційних систем iOS та Windows
з використанням технології .NET MAUI».

## Структура

- `SplineFourier.Core` — чиста математика без залежності від UI: метод прогонки
  (`TridiagonalSolver`), природний кубічний сплайн (`CubicSpline`), многочлен Лагранжа,
  ряд Фур'є (`FourierSeries`).
- `SplineFourier.Tests` — xUnit-тести цієї математики.
- `SplineFourierApp` — .NET MAUI додаток: дві сторінки (Сплайни, Ряд Фур'є),
  малювання графіків через `Microsoft.Maui.Graphics`, папка `Platforms` для iOS та Windows.

## Запуск на Windows (потрібен Visual Studio 2026 з робочим навантаженням ".NET Multi-platform App UI")

1. Відкрити `SplineFourierMaui.sln`.
2. Стартовий проєкт — `SplineFourierApp`, ціль запуску — "Windows Machine". F5.

Із командного рядка:
`dotnet run --project SplineFourierApp -f net10.0-windows10.0.19041.0`

## Запуск на iPhone (потрібен Mac з Xcode)

Див. розділ в чаті/пояснювальній записці: або Visual Studio на Windows + "Pair to Mac",
або VS Code з розширенням ".NET MAUI" на самому Mac:
`dotnet build SplineFourierApp -f net10.0-ios -t:Run -p:_DeviceName=:v2:udid=<UDID_ВАШОГО_IPHONE>`

Перед першим запуском у `SplineFourierApp.csproj` змініть `ApplicationId` на унікальний.

## Тести

`dotnet test SplineFourier.Tests`
