# LW5 — журнал TDD (Red → Green → Refactor)

**Варіант:** 14
**Сервіс для TDD:** варіант + 5 = **19 → `NumberParser`** (парсинг чисел з рядка, `FormatException`)
**Проєкт:** `MIA_LW5.App/Services/NumberParser.cs`
**Тестовий проєкт:** `MIA_LW5.App.Tests/Services/NumberParserTests.cs`
**Команда:** `dotnet test MIA_LW5.App.Tests/MIA_LW5.App.Tests.csproj`

Сервіс розроблявся виключно ітераціями TDD: спочатку оголошувалися методи-заглушки з
`NotImplementedException`, потім писалися тести, які падали, далі — мінімальна реалізація,
після чого виконувався рефакторинг зі збереженням «зеленого» статусу.

---

## Цикл 1 — `ParseInt(string?)`

### Red

Заглушка:

```csharp
public int ParseInt(string? value)
{
    throw new NotImplementedException("ParseInt ще не реалізовано (етап Red).");
}
```

Тести: `ParseInt_WithPositiveValue_ReturnsInteger`,
`ParseInt_WithValidInput_ReturnsExpectedValue` (`[Theory]`/`[InlineData]`),
`ParseInt_WithNull_ThrowsArgumentNullException`,
`ParseInt_WithInvalidInput_ThrowsFormatException` (`[Theory]`/`[InlineData]`).

Результат запуску:

```
Failed!  - Failed:    11, Passed:    23, Skipped:     0, Total:    34
```

Причина падіння:

```
System.NotImplementedException : ParseInt ще не реалізовано (етап Red).
   at MIA_LW5.App.Services.NumberParser.ParseInt(String value)
```

### Green

Мінімальна реалізація: перевірка `null`, видалення пробілів-розділювачів тисяч,
`int.TryParse` з `NumberStyles.AllowLeadingSign` та `InvariantCulture`; у разі невдачі —
`FormatException`.

```
Passed!  - Failed:     0, Passed:    34, Skipped:     0, Total:    34
```

---

## Цикл 2 — `ParseDouble(string?)`

### Red

Додано тести: `ParseDouble_WithValidInput_ReturnsExpectedValue` (`3.14`, `3,14`, `1 234,5`,
`-0,5`, `1e3`), `ParseDouble_WithNull_ThrowsArgumentNullException`,
`ParseDouble_WithInvalidInput_ThrowsFormatException` (`""`, `"1,2,3"`, `"3.14.15"`).

```
Failed!  - Failed:    11, Passed:    34, Skipped:     0, Total:    45
```

Причина падіння:

```
System.NotImplementedException : ParseDouble ще не реалізовано (етап Red).
   at MIA_LW5.App.Services.NumberParser.ParseDouble(String value)
```

### Green

Мінімальна реалізація: та сама нормалізація + заміна десяткової коми на крапку,
`double.TryParse` з `NumberStyles.Float`.

```
Passed!  - Failed:     0, Passed:    45, Skipped:     0, Total:    45
```

---

## Цикл 3 — `TryParseInt(string?, out int)`

### Red

Додано тести: `TryParseInt_WithValidInput_ReturnsTrueAndValue` (`"42"`, `"  -15  "`, `"2 000"`),
`TryParseInt_WithInvalidInput_ReturnsFalseAndZero` (`null`, `""`, `"   "`, `"abc"`, `"12,5"`,
`"9999999999999"`).

```
Failed!  - Failed:     9, Passed:    45, Skipped:     0, Total:    54
```

Причина падіння:

```
System.NotImplementedException : TryParseInt ще не реалізовано (етап Red).
   at MIA_LW5.App.Services.NumberParser.TryParseInt(String value, Int32& result)
```

### Green

Мінімальна реалізація: `null`/порожній рядок → `false` без винятку, `result = 0`;
інакше — нормалізація та `int.TryParse`.

```
Passed!  - Failed:     0, Passed:    54, Skipped:     0, Total:    54
```

---

## Refactor

Після третього циклу дублювання нормалізації прибрано:

- `RequireText(value, parameterName)` — перевірка `null` (`ArgumentNullException`) та
  порожнього рядка (`FormatException`);
- `TryNormalize(value, out text)` — спільна нормалізація (trim, пробіли, NBSP);
- `TryParseInt` використовує `TryNormalize` без винятків.

Поведінка не змінилася — усі тести залишилися зеленими:

```
Passed!  - Failed:     0, Passed:    54, Skipped:     0, Total:    54
```

---

## Підсумок

| Цикл | Метод | Red | Green |
|---|---|---|---|
| 1 | `ParseInt` | 11 failed / 23 passed | 34 / 34 |
| 2 | `ParseDouble` | 11 failed / 34 passed | 45 / 45 |
| 3 | `TryParseInt` | 9 failed / 45 passed | 54 / 54 |
| Refactor | — | — | 54 / 54 |
