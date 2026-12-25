# Лекція 5. .NET MAUI: MVVM

Екрани з лекції 4 гарні й німі. Вигадані дані лежать у розмітці, кнопка «+» нічого не робить. Сьогодні за кожною сторінкою з'явиться той, хто думає: знає, що показати, що дозволено натиснути й куди перейти. А сторінка лишиться сторінкою.

**Частина 1** пояснює теорію на двох маленьких прикладах. Спершу лічильник із одним числом і однією кнопкою: на ньому видно механізм. Потім «Список справ»: додати, позначити, прибрати, знайти. **Частина 2** проводить ті самі поняття, в тому самому порядку, крізь застосунок студії.

| | Частина 1. Теорія | Частина 2. Практика |
|:---------|:----------------------|:----------------------|
| приклад | лічильник, далі список справ | екрани GymBooking |
| що на вході | сторінки й елементи (лекція 4) | зверстані екрани й бекенд (лекції 1–4) |
| що на виході | вміння розділити вигляд і поведінку | екрани працюють і покриті тестами |

Таблиця 5.1 — Дві частини лекції

Після лекції ви зможете пояснити, навіщо екранові двоє «авторів»; прив'язати елемент до властивості й знайти причину, чому він не оновився; написати команду, зокрема асинхронну; провести екран крізь завантаження, порожнечу й помилку; перейти на іншу сторінку, не торкаючись Shell; перевірити форму й показати помилку біля свого поля; протестувати все це без телефона.

> **Код прикладу.** Тека `code`: у `Todo.Core` вся поведінка, у `Todo.App` сторінки MAUI, у `Todo.Tests` тести. Застосунок: `dotnet build code/Todo.App -t:Run -f net11.0-android`. Тести: `dotnet run --project code/Todo.Tests`, емулятор їм не потрібен.

# Частина 1. Теорія

## 5.1 Навіщо розділяти екран і логіку

### Лічильник, який писали тричі

Студент написав застосунок: рахує зроблені справи, а після третьої пропонує відпочити. Код поклав туди, куди запропонував шаблон, у файл сторінки.

**Лістинг 5.1** — Усе в одному місці: вигляд і поведінка (`code/Todo.App/Pages/CodeBehindPage.xaml.cs`)

```csharp
public partial class CodeBehindPage : ContentPage
{
    private int _count;

    public CodeBehindPage() => InitializeComponent();

    private void OnAdd(object? sender, EventArgs e)
    {
        _count++;
        CountLabel.Text = $"Зроблено справ: {_count}";
        AddButton.IsEnabled = _count < 3;
    }
}
```

Дванадцять рядків, усе працює. Наступного тижня попросили три речі. Показувати те саме число ще й у заголовку. Зробити віджет із тим самим лічильником. І написати тест, що після третьої справи кнопка вимикається.

Перше додало ще один рядок у `OnAdd`, і в кожен майбутній метод, який змінить число. Друге змусило скопіювати правило «не більше трьох» у другий файл. Третє виявилося неможливим: щоб створити `CodeBehindPage`, потрібні Android, вікно й палець.

> **Визначення 5.1. Файл коду сторінки** (code-behind) — друга половина класу сторінки, написана мовою C\#; має прямий доступ до елементів розмітки за їхніми іменами.

Біда не в самому файлі. Біда в тому, що в ньому змішалися три різні знання: *скільки* справ зроблено, *що дозволено* і *який елемент* це показує. Перші два лишаться правдою й на годиннику, і в тесті. Третє правдиве лише на цій сторінці.

### Хто з ким говорить: MVC, MVP, MVVM

Розділяти їх почали давно. У 1979 році Трюґве Реенскауґ запропонував поділ на модель, вигляд і контролер [1]. Далі змінювалося одне: хто оновлює екран.

| Шаблон | Хто приймає дотик | Хто оновлює вигляд | Чи знає посередник про вигляд |
|:---|:-------------------|:--------------------|:-------------------|
| MVC, 1979 | контролер | вигляд сам стежить за моделлю | так |
| MVP, 1996 | вигляд передає презентерові | презентер викликає методи вигляду | так, через інтерфейс |
| MVVM, 2005 | прив'язка викликає команду | прив'язка перечитує властивість | **ні** |

Таблиця 5.2 — Три способи розділити екран

![Рисунок 5.1 — Хто про кого знає в трьох шаблонах](figures/whoknows.png){width=6.2in}

> **Визначення 5.2. MVVM** (Model–View–ViewModel) — шаблон, за яким *вигляд* (View) прив'язано до *моделі вигляду* (ViewModel), що тримає стан екрана й дії людини, а *модель* (Model) містить дані й правила і не знає ні про перше, ні про друге [2].

![Рисунок 5.2 — Три ролі й напрям знань між ними](figures/mvvm.png){width=5.6in}

Подивіться на рисунок 5.2 і знайдіть стрілку, якої немає. ViewModel не посилається на View. Вона *повідомляє*, що змінилася, а хто це почує, її не обходить: сторінка, дві сторінки, віджет чи тест. Саме через відсутню стрілку тест і став можливим.

### Що кому належить

| Знання | Чиє | Приклад |
|:-----------------------------|:-------------|:------------------------------|
| якого кольору кнопка | View | `BackgroundColor`, стиль |
| чи можна зараз натиснути | ViewModel | `CanExecute`, `CanAdd` |
| який текст показати | ViewModel | «Лишилося: 2» |
| де його показати | View | `Grid.Row="2"` |
| чи можна двічі записатися на заняття | Model | правило в агрегаті |
| куди перейти після збереження | ViewModel | маршрут |
| якою анімацією | View | Shell |

Таблиця 5.3 — Розподіл знань

Перевірка проста. Уявіть, що замість телефона голосовий помічник. Усе, що йому однаково потрібно, належить ViewModel. Усе, що втратило сенс, належить View.

> **Типова помилка. Кнопка у ViewModel.** *Симптом:* у ViewModel є `using Microsoft.Maui.Controls` і властивість `Color`. *Чому:* так коротше. *Наслідок:* тест не компілюється без MAUI, а темна тема ламає екран. *Як виправити:* ViewModel каже `IsUrgent`, а колір вибирає тригер або конвертер.

<!-- -->

> **Поясніть своїми словами.** Чи порушує MVVM обробник `Clicked`, який запускає анімацію кнопки? А той, що зберігає файл?

## 5.2 Прив'язка даних

### Дві половини одного рядка

**Лістинг 5.2** — Лічильник із прив'язками (`code/Todo.App/Pages/CounterPage.xaml`)

```xml
<ContentPage.BindingContext>
    <core:CounterViewModel />
</ContentPage.BindingContext>

<VerticalStackLayout Padding="16" Spacing="12">
    <Label Text="{Binding CountText}" FontSize="24" />
    <Button Text="Ще одна" Command="{Binding AddCommand}" />
</VerticalStackLayout>
```

У сторінці немає ні `CountLabel.Text =`, ні `Clicked`. Є два рядки у фігурних дужках.

> **Визначення 5.3. Прив'язка даних** (data binding) — оголошений зв'язок між властивістю елемента (*ціль*) і властивістю об'єкта (*джерело*), за яким платформа сама переносить значення, коли воно змінюється.

![Рисунок 5.3 — Чотири частини прив'язки](figures/bindparts.png){width=5.8in}

Прочитаймо рисунок 5.3 на прикладі `Text="{Binding CountText}"`. *Ціль* напис, а точніше його властивість `Text`. *Шлях* `CountText`. *Джерело* в рядку не названо, отже це `BindingContext`. *Режим* теж не названо, отже типовий для цієї властивості.

Ціллю може бути лише прив'язувана властивість (розділ 4.12). Джерелом може бути будь-який об'єкт.

### Звідки береться джерело

> **Визначення 5.4. Контекст прив'язки** (`BindingContext`) — об'єкт, який елемент і всі його нащадки вважають джерелом прив'язок, якщо не вказано іншого.

![Рисунок 5.4 — Контекст успадковується вниз, а шаблон рядка його змінює](figures/context.png){width=5.6in}

Сторінка отримала ViewModel один раз, і її бачать усі елементи. У списку інакше: кожен рядок отримує *свій* об'єкт, тому `{Binding Title}` усередині шаблону означає назву саме цієї справи.

А що робити, коли кнопка «Прибрати» стоїть у рядку, а команда належить усьому екранові? Попросити джерело вище по дереву:

**Лістинг 5.3** — Кнопка рядка кличе команду сторінки (`code/Todo.App/Pages/TodoListPage.xaml`)

```xml
<Button Grid.Column="2" Text="Прибрати"
        BackgroundColor="Transparent" TextColor="{StaticResource Danger}"
        Command="{Binding RemoveCommand, x:DataType=core:TodoListViewModel,
            Source={RelativeSource AncestorType={x:Type core:TodoListViewModel}}}"
        CommandParameter="{Binding .}" />
```

`RelativeSource AncestorType` іде вгору, доки не знайде контекст потрібного типу. `CommandParameter="{Binding .}"` передає команді сам рядок: крапка означає «увесь об'єкт».

| Джерело | Запис | Коли |
|:---------------------|:--------------------------------|:------------------------|
| успадкований контекст | `{Binding Title}` | майже завжди |
| інший елемент сторінки | `Source={x:Reference Size}` | повзунок керує написом |
| предок | `Source={RelativeSource AncestorType=…}` | з рядка до сторінки |
| сам елемент | `Source={RelativeSource Self}` | ширина за висотою |
| статичне значення | `Source={x:Static …}` | сталі, вигадані дані |

Таблиця 5.4 — Звідки взяти джерело

**Лістинг 5.4** — Повзунок міняє розмір напису, C\# не потрібен (`code/Todo.App/Pages/SourcePage.xaml`)

```xml
<VerticalStackLayout Padding="16" Spacing="12">
    <Slider x:Name="Size" Minimum="12" Maximum="48" Value="24" />
    <Label Text="Розмір шрифту"
           FontSize="{Binding Value, Source={x:Reference Size}, x:DataType=Slider}" />
    <Label Text="{Binding Value, Source={x:Reference Size}, x:DataType=Slider,
                          StringFormat='{0:F0} одиниць'}" />
</VerticalStackLayout>
```

![Рисунок 5.5 — Джерело прив'язки є сусіднім елементом](figures/todo-source.png){width=3.4in}

### У який бік

![Рисунок 5.6 — Режими прив'язки: хто кому передає значення](figures/modes.png){width=5.6in}

Напис лише показує, поле ще й приймає. Тому `Label.Text` за замовчуванням `OneWay`, а `Entry.Text`, `CheckBox.IsChecked`, `Picker.SelectedItem` є `TwoWay`. Писати режим доводиться рідко: переважно `Mode=OneTime` для того, що ніколи не зміниться.

> **Типова помилка. Поле показує, але не зберігає.** *Симптом:* людина ввела ім'я, а у ViewModel порожньо. *Чому:* властивість у ViewModel не має `set`, і двобічна прив'язка мовчки стала однобічною. *Як виправити:* додати `set`; якщо він навмисне закритий, показувати значення в `Label`, а не в `Entry`.

### Щоб помилку знайшов компілятор

`{Binding CountTxt}` із друкарською помилкою не зупинить програму. Поле лишиться порожнім, а в журналі з'явиться рядок, якого ніхто не читає. Рятує один атрибут:

```xml
<ContentPage x:DataType="core:CounterViewModel" …>
```

> **Визначення 5.5. Компільована прив'язка** (compiled binding) — прив'язка, для якої під час збирання відомий тип джерела; компілятор перевіряє назву властивості й генерує прямий виклик замість пошуку за іменем.

Вигода подвійна: помилку видно під час збирання, а довгий список гортається швидше, бо не шукає властивості за назвою. Шаблон рядка змінює контекст, тому `x:DataType` потрібен і в ньому.

Рисунок 5.7 показує таку помилку на картці напою з лекції 4. Напис прив'язали до `DrinkTitle`, а властивість зветься `DrinkName`.

![Рисунок 5.7 — Помилка в назві властивості: розмітка, екран, список помилок](figures/ide-typo.png){width=6.3in}

Типово це лише попередження: застосунок запуститься з порожнім місцем замість назви. Як зробити з нього помилку, покажемо в розділі 5.12.

### Підготувати значення

Дані рідко мають той вигляд, у якому їх читають.

**Лістинг 5.5** — Чотири способи підготувати текст (`code/Todo.App/Pages/FormatPage.xaml`)

```xml
<Label Text="{Binding Due, StringFormat='До {0:d MMMM}'}" />
<Label Text="{Binding Due, Converter={StaticResource DueText}}" />
<Label Text="{Binding Note, TargetNullValue='Без примітки'}" />
<Label>
    <Label.Text>
        <MultiBinding StringFormat="{}{0}, {1:dd.MM}">
            <Binding Path="Title" />
            <Binding Path="Due" />
        </MultiBinding>
    </Label.Text>
</Label>
```

![Рисунок 5.8 — Формат, конвертер, заміна порожнього, два джерела](figures/todo-format.png){width=3.4in}

| Засіб | Що робить | Коли брати |
|:------------------|:-------------------------------|:-------------------------|
| `StringFormat` | вставляє значення в шаблон | дата, число, підпис |
| `TargetNullValue` | замінює `null` | «Без примітки» |
| `FallbackValue` | замінює, коли прив'язка не вдалася | джерела ще немає |
| `IValueConverter` | перетворює будь-що на будь-що | правило повторюється на кількох екранах |
| `MultiBinding` | збирає кілька джерел | рядок із назви й дати |
| властивість ViewModel | готовий текст | текст має зміст і його варто тестувати |

Таблиця 5.5 — Де готувати значення

> **Визначення 5.6. Конвертер значень** (value converter) — клас з інтерфейсом `IValueConverter`, який перетворює значення джерела на значення цілі, а за потреби й назад.

**Лістинг 5.6** — Дата, сказана словом (`code/Todo.App/DueConverter.cs`)

```csharp
public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
{
    if (value is not DateOnly due) return "Без терміну";

    return (due.DayNumber - DateOnly.FromDateTime(DateTime.Today).DayNumber) switch
    {
        < 0 => "Прострочено",
        0 => "Сьогодні",
        1 => "Завтра",
        _ => due.ToString("d MMMM", culture),
    };
}
```

Останній рядок таблиці 5.5 найважливіший. Коли вагаєтеся між конвертером і властивістю, спитайте: «Чи захочу я це перевірити тестом?» «Лишилося: 2» захочу. «Синій чи сірий» ні.

> **Поясніть своїми словами.** Чому `ConvertBack` у нашому конвертері кидає виняток і чому це ніколи не станеться, поки ціль є написом?

## 5.3 Сповіщення про зміни

### Кнопка, яка нічого не робить

Лічильник переписали на прив'язки. Клас зовсім простий:

**Лістинг 5.7** — Лічильник, який змінюється мовчки (`code/Todo.Core/Counters.cs`)

```csharp
public sealed class SilentCounter
{
    public int Count { get; private set; }

    public void Add() => Count++;
}
```

Натискаємо. Ще раз. На екрані «Зроблено справ: 0». Зупиняємося в налагоджувачі: `Count` дорівнює двом.

![Рисунок 5.9 — Дані змінилися, екран про це не знає](figures/todo-silent.png){width=3.0in}

Прив'язка прочитала значення, коли сторінка з'явилася, і чекає. Опитувати всі властивості щосекунди було б марно. Хтось має *сказати*, що варто перечитати.

> **Визначення 5.7. Сповіщення про зміну** (change notification) — подія `PropertyChanged` інтерфейсу `INotifyPropertyChanged`, якою об'єкт повідомляє ім'я властивості, що стала іншою.

**Лістинг 5.8** — Лічильник, який говорить (`code/Todo.Core/Counters.cs`)

```csharp
public sealed class CounterByHand : INotifyPropertyChanged
{
    private int _count;

    public CounterByHand() => AddCommand = new SimpleCommand(() => Count++, () => Count < 3);

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Count
    {
        get => _count;
        private set
        {
            if (_count == value) return;

            _count = value;
            Changed();
            Changed(nameof(CountText));
            AddCommand.Refresh();
        }
    }

    public string CountText => $"Зроблено справ: {Count}";

    public SimpleCommand AddCommand { get; }

    private void Changed([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
```

![Рисунок 5.10 — Від дотику до нового напису](figures/notify.png){width=6.0in}

Подія несе лише ім'я, без нового значення. Екран прочитає його сам, коли буде готовий. Тому на рисунку 5.10 після події йде ще один виклик.

### Обчислювана властивість

`CountText` не має поля, вона складається з `Count`. Сама про себе вона не повідомить, тож це мусить зробити `Count`: рядок `Changed(nameof(CountText))`.

Саме його забувають найчастіше. Правило: коли пишете властивість зі стрілкою `=>`, знайдіть усе, від чого вона залежить, і в кожному місці повідомте про неї.

### Список, який росте

Властивість `Items` не змінюється, коли до списку додали рядок: список *той самий*. Отже, `PropertyChanged` тут не допоможе. Потрібна інша подія, від самого списку.

> **Визначення 5.8. ObservableCollection** — список, який повідомляє про кожне додавання, видалення й заміну елемента подією `CollectionChanged`.

| Що змінилося | Хто повідомляє | Що перемалює екран |
|:-----------------------|:---------------------------|:------------------|
| додали рядок | `ObservableCollection` | один новий рядок |
| поставили позначку в рядку | сам рядок, `PropertyChanged` | позначку |
| підмінили весь список | властивість екрана | усе |
| змінили поле звичайного `List` | ніхто | нічого |

Таблиця 5.6 — Чотири зміни й три різні сповіщення

Другий рядок таблиці 5.6 пояснює, навіщо справі у списку власна маленька ViewModel:

**Лістинг 5.9** — Рядок списку теж говорить (`code/Todo.Core/TodoItemViewModel.cs`)

```csharp
public sealed partial class TodoItemViewModel(TodoItem item) : ObservableObject
{
    public int Id => item.Id;

    public string Title => item.Title;

    public DateOnly? Due => item.Due;

    [ObservableProperty]
    public partial bool Done { get; set; } = item.Done;
}
```

> **Типова помилка. Замінити колекцію, не сказавши.** *Симптом:* після оновлення список на екрані старий. *Чому:* написали `Items = new(...)`, а екран досі слухає попередню. *Як виправити:* тримати колекцію незмінною (`{ get; }`) й міняти вміст, як у нашому прикладі, або повідомляти про заміну властивості.

### Довідник: «на екрані не те»

| Що бачу | Перше, що перевірити |
|:------------------------------|:---------------------------------------|
| порожньо від самого початку | назва в прив'язці; чи встановлено `BindingContext` |
| перше значення є, далі не міняється | чи є `PropertyChanged`; чи змінили властивість, а не поле |
| міняється одне, а похідне ні | `NotifyPropertyChangedFor` |
| рядок додали, а його немає | `List` замість `ObservableCollection` |
| виняток «інший потік» | зміна поза потоком інтерфейсу (розділ 5.6) |
| введене губиться | немає `set` або режим `OneWay` |

Таблиця 5.7 — Шість симптомів і де шукати

## 5.4 Команди

### Дія теж може бути властивістю

Напис прив'язали, лишилася кнопка. Подія `Clicked` хоче метод *сторінки*, а дія живе у ViewModel. Отже, дію треба зробити об'єктом.

> **Визначення 5.9. Команда** (command) — об'єкт з інтерфейсом `ICommand`, що поєднує дію (`Execute`) і відповідь на запитання, чи можна її виконати зараз (`CanExecute`).

**Лістинг 5.10** — Найпростіша команда (`code/Todo.Core/Counters.cs`)

```csharp
public sealed class SimpleCommand(Action execute, Func<bool> canExecute) : ICommand
{
    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => canExecute();

    public void Execute(object? parameter) => execute();

    public void Refresh() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
```

![Рисунок 5.11 — Кнопка питає дозволу, перш ніж діяти](figures/command.png){width=5.8in}

Кнопка питає `CanExecute` і вимикається сама. Питає вона двічі: під час прив'язки і щоразу, коли почує `CanExecuteChanged`. Забули викликати подію, і кнопка назавжди лишиться такою, якою була першої секунди.

![Рисунок 5.12 — Лічильник: на початку і після третьої справи](figures/todo-counter.png){width=4.6in}

### Параметр

Одна команда обслуговує весь список, тож їй треба знати, котрий рядок. У розмітці це `CommandParameter="{Binding .}"`, а в коді аргумент методу. Параметр мусить бути потрібного типу: рядок `"5"` із розмітки не перетвориться на число сам.

### Подія, для якої немає команди

`Button`, `TapGestureRecognizer`, `RefreshView`, `SearchBar`, `Entry` (через `ReturnCommand`) команду мають. А `Slider.DragCompleted` чи поява сторінки ні. Є два чесні шляхи.

- **Рядок у файлі коду.** `_viewModel.LoadCommand.Execute(null)` в `OnAppearing`. Рішення тут не ухвалюють, лише передають далі.
- **Поведінка** `EventToCommandBehavior` із бібліотеки CommunityToolkit.Maui. Варта того, коли таких місць багато.

Порожній файл коду не є метою. Метою є файл, у якому *немає чого тестувати*.

> **Типова помилка. Логіка в `CanExecute`, а повідомлення нема.** *Симптом:* кнопка «Додати» сіра, хоча назву вже набрано. *Чому:* `NewTitle` змінився, а команда про це не знає. *Як виправити:* `[NotifyCanExecuteChangedFor(nameof(AddCommand))]` на властивості, від якої залежить дозвіл.

## 5.5 CommunityToolkit.Mvvm

### Хто напише ці тридцять рядків

Лічильник, написаний руками, зайняв тридцять рядків на одне число. На екрані студії властивостей п'ятнадцять. Код однаковий, а отже, його має писати машина.

> **Визначення 5.10. Генератор вихідного коду** (source generator) — частина компілятора, яка читає ваш код і додає до збірки нові файли C\#.

**Лістинг 5.11** — Те саме з генератором (`code/Todo.Core/Counters.cs`)

```csharp
public sealed partial class CounterViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText))]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    public partial int Count { get; private set; }

    public string CountText => $"Зроблено справ: {Count}";

    private bool CanAdd => Count < 3;

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private void Add() => Count++;
}
```

![Рисунок 5.13 — Що написали ви і що дописав генератор](figures/generator.png){width=6.2in}

| Атрибут | Що генерує |
|:-----------------------------------|:-------------------------------------|
| `[ObservableProperty]` | поле, перевірку «чи змінилося», подію |
| `[NotifyPropertyChangedFor]` | подію для похідної властивості |
| `[NotifyCanExecuteChangedFor]` | повідомлення команді |
| `[RelayCommand]` | властивість `AddCommand` з методу `Add` |
| `partial void OnXChanged(…)` | місце для вашого коду після зміни |

Таблиця 5.8 — П'ять речей, які пише бібліотека

Це не магія, яку не можна побачити. У Visual Studio поставте курсор на `AddCommand` і натисніть `F12`: відкриється згенерований файл. Там той самий код, що в лістингу 5.8, лише довший і без помилок.

Клас має бути `partial`: другу половину пише генератор. Без цього слова компілятор скаже про це сам.

### Повідомлення між екранами

Два екрани показують ту саму справу. Один її змінив. Як дізнається другий, якщо вони не знайомі? Бібліотека має `WeakReferenceMessenger`: один надсилає повідомлення, інші підписані на його тип. Хто підписаний, відправник не знає. Докладно на цьому зупинимося в лекції 6, коли екранів і пристроїв стане кілька.

> **Поясніть своїми словами.** Команда зветься `AddCommand`, а метод `Add`. Як зватиметься команда для методу `LoadAsync`? Перевірте в згенерованому коді.

## 5.6 Асинхронність

### Один потік на все

> **Визначення 5.11. Потік інтерфейсу** (UI thread) — єдиний потік, який малює екран, приймає дотики й може змінювати елементи; усе це стоїть у нього в одній черзі.

Телефон оновлює зображення 60 разів на секунду, тобто на один кадр є 16 мілісекунд. Зайняли потік на дві секунди читанням файлу, і 120 кадрів не намальовано. Кнопка не відреагувала, список не гортається, а за п'ять секунд Android запитає: «Закрити застосунок?»

![Рисунок 5.14 — Той самий файл: читаємо на потоці екрана і чекаємо збоку](figures/uithread.png){width=6.3in}

> **Визначення 5.12. Асинхронна операція** — робота, яку розпочали й не стоять над нею: потік повертається до черги, а решта методу виконається, коли прийде результат.

У C\# це `await`. Метод на цьому слові зупиняється, *потік* ні.

**Лістинг 5.12** — Завантаження списку справ (`code/Todo.Core/TodoListViewModel.cs`)

```csharp
private async Task LoadAsync()
{
    State = PageState.Loading;
    try
    {
        var items = await store.LoadAsync();
        Items.Clear();
        foreach (var item in items) Show(item);
        State = Items.Count == 0 ? PageState.Empty : PageState.Content;
    }
    catch (IOException)
    {
        ErrorMessage = "Не вдалося прочитати справи. Спробуйте ще раз.";
        State = PageState.Error;
    }
}
```

Після `await` код продовжується на тому самому потоці екрана. Тому `Items.Add` тут безпечний, хоча читав файл хтось інший.

| Робота | Що робити |
|:--------------------------------|:-----------------------------------|
| мережа, файл | `await`, потік вільний сам |
| важке обчислення | `await Task.Run(() => …)` |
| SQLite | `Task.Run`: її «асинхронні» методи насправді синхронні [3] |
| оновити екран із фонового потоку | `MainThread.BeginInvokeOnMainThread` |

Таблиця 5.9 — Де виконувати роботу

> **Типова помилка. Дочекатися через `.Result`.** *Симптом:* застосунок завис назавжди. *Чому:* потік екрана чекає на результат, а результат чекає, коли звільниться потік екрана. *Як виправити:* `await` аж до самого верху. Одного `.Result` досить, щоб зупинити все.

### Асинхронна команда

**Лістинг 5.13** — Додати справу (`code/Todo.Core/TodoListViewModel.cs`)

```csharp
private async Task AddAsync()
{
    Show(await store.AddAsync(NewTitle.Trim(), due: null));
    NewTitle = "";
    State = PageState.Content;
}
```

`[RelayCommand]` над методом, який повертає `Task`, створює `AsyncRelayCommand`. Вона вміє дві речі, яких немає у звичайної. Доки метод триває, `CanExecute` каже «ні», отже подвійний дотик не додасть справи двічі. А тест може її дочекатися: `await screen.AddCommand.ExecuteAsync(null)`.

### async void

Метод `async void` не має чого віддати тому, хто його викликав. Дочекатися його не можна, а виняток із нього не спіймає ніхто, і застосунок закриється без слів. Дозволений він лише там, де сигнатуру нав'язано: обробник події, `OnAppearing`. І то всередині має бути лише виклик команди.

### Відповідь, яка запізнилася

Людина набирає «кава». На кожну літеру йде пошук: «к», «ка», «кав», «кава». Відповідь на «к» найдовша, бо збігів найбільше, і приходить останньою. На екрані слово «кава», а під ним сотня справ на «к».

> **Визначення 5.13. Стан гонитви** (race condition) — ситуація, коли результат залежить від того, котра з операцій завершиться першою.

> **Визначення 5.14. Гасіння брязкоту** (debounce) — прийом, за якого на низку частих подій відповідають один раз, після паузи.

**Лістинг 5.14** — Пауза, скасування, лише остання відповідь (`code/Todo.Core/SearchViewModel.cs`)

```csharp
partial void OnTextChanged(string value)
{
    _current?.Cancel();
    _current = new CancellationTokenSource();
    Running = SearchAsync(value, _current.Token);
}
```

**Лістинг 5.15** — Пошук, який можна перервати (`code/Todo.Core/SearchViewModel.cs`)

```csharp
private async Task SearchAsync(string text, CancellationToken ct)
{
    try
    {
        await Task.Delay(TimeSpan.FromMilliseconds(300), time, ct);
        var found = await store.SearchAsync(text, ct);
        ct.ThrowIfCancellationRequested();
        Found = found;
    }
    catch (OperationCanceledException)
    {
        // Людина вже набрала щось інше: ця відповідь нікому не потрібна.
    }
}
```

![Рисунок 5.15 — Чотири літери, одне звернення до сховища](figures/debounce.png){width=6.2in}

`CancellationToken` працює на два боки. Він *просить* сховище зупинитися, а якщо воно встигло відповісти, рядок `ThrowIfCancellationRequested` не дає старій відповіді потрапити на екран.

> **Поясніть своїми словами.** Що зміниться, якщо прибрати паузу, але лишити скасування? А якщо навпаки?

## 5.7 Стани екрана

### Три прапорці, вісім комбінацій

Перший варіант екрана зазвичай має `IsLoading`, `IsEmpty`, `HasError`. Три прапорці дають вісім комбінацій, а змістовних з них чотири. Решта, наприклад «завантажується, порожньо і помилка», одного дня станеться на очах у замовника.

> **Визначення 5.15. Стан екрана** (page state) — одне значення, яке каже, що екран показує зараз: завантаження, вміст, порожнечу чи помилку.

![Рисунок 5.16 — Стани екрана і переходи між ними](figures/states.png){width=5.4in}

Перелічення замість прапорців робить неможливе невимовним: `State` має рівно одне значення. Той самий прийом ми бачили в лекції 1 на стані замовлення.

### Як показати

Панель лежить у тій самій клітинці сітки, що й список, і накриває його. Коли стан `Content`, вона зникає.

**Лістинг 5.16** — Одна панель на три стани (`code/Todo.App/StateView.xaml`)

```xml
<ContentView.Triggers>
    <DataTrigger TargetType="ContentView" Value="{x:Static core:PageState.Content}"
                 Binding="{Binding State, Source={x:Reference Self}}">
        <Setter Property="IsVisible" Value="False" />
    </DataTrigger>
</ContentView.Triggers>
<VerticalStackLayout BindingContext="{x:Reference Self}" Spacing="16" VerticalOptions="Center">
    <ActivityIndicator IsRunning="{Binding IsLoading}" IsVisible="{Binding IsLoading}"
                       Color="{StaticResource Brand}" />
    <Label Text="{Binding Message}" HorizontalTextAlignment="Center" />
    <Button Text="Спробувати ще раз" IsVisible="{Binding IsError}"
            Command="{Binding RetryCommand}" HorizontalOptions="Center" />
</VerticalStackLayout>
```

![Рисунок 5.17 — Порожньо, помилка, дані](figures/todo-states.png){width=6.2in}

| Стан | Обов'язково | Зайве |
|:-------------|:-------------------------------|:------------------------|
| завантаження | що саме чекаємо | вікно, яке блокує все |
| порожньо | чому і що зробити | «Даних немає» |
| помилка | що сталося людською мовою, кнопка «ще раз» | текст винятку |
| вміст | дані | |

Таблиця 5.10 — Що сказати в кожному стані

Кнопка «Спробувати ще раз» прив'язана до тієї самої `LoadCommand`. Окремого коду для повтору немає: повторити означає завантажити.

> **Типова помилка. Ловити все підряд.** *Симптом:* `catch (Exception)`, і людина бачить «Перевірте з'єднання», хоча насправді в коді ділення на нуль. *Як виправити:* ловити те, що *очікуєте* (`IOException`), і відповідати на нього словами. Решту має побачити журнал, а не людина.

## 5.8 Навігація в MVVM

### Куди, але не як

Після збереження треба повернутися. `Shell.Current.GoToAsync("..")` у ViewModel працює, але тягне за собою MAUI, вікно й телефон у кожен тест.

Рішення вже знайоме з лекції 3: порт. ViewModel каже, *куди*, а застосунок знає, *як*.

**Лістинг 5.17** — Два порти екрана (`code/Todo.Core/Model.cs`)

```csharp
public interface INavigator
{
    Task GoToAsync(string route);

    Task BackAsync();
}
```

**Лістинг 5.18** — Адаптер: той самий порт через Shell (`code/Todo.App/Adapters.cs`)

```csharp
public sealed class ShellNavigator : INavigator
{
    public Task GoToAsync(string route) => Shell.Current.GoToAsync(route);

    public Task BackAsync() => Shell.Current.GoToAsync("..");
}
```

> **Визначення 5.16. Маршрут** (route) — текстова адреса сторінки в Shell; за нею сторінку відкривають, не створюючи її об'єкта.

![Рисунок 5.18 — Стос сторінок і чотири маршрути](figures/stack.png){width=6.2in}

| Маршрут | Що робить |
|:--------------------|:---------------------------------------|
| `new` | кладе сторінку зверху |
| `..` | знімає верхню |
| `../todo?id=5` | знімає верхню й кладе іншу |
| `//main/list` | починає з чистого стосу |

Таблиця 5.11 — Чотири види маршрутів

### Що передати

Маршрут є рядком, тож і передають рядок: ідентифікатор. Не сам об'єкт. Поки людина читала сторінку, справу могли змінити, і передана копія вже застаріла. Нова сторінка прочитає свіжі дані сама.

Сторінка або її ViewModel отримує параметри через `IQueryAttributable`:

**Лістинг 5.19** — Прийняти параметр (`code/Todo.App/Pages/TodoPage.xaml.cs`)

```csharp
public partial class TodoPage : ContentPage, IQueryAttributable
{
    public TodoPage() => InitializeComponent();

    public void ApplyQueryAttributes(IDictionary<string, object> query) =>
        Number.Text = $"Справа № {query["id"]}";
}
```

### Запитати людину

«Прибрати справу?» теж вимагає екрана. Другий порт, `IDialogs`, повертає просто `bool`:

**Лістинг 5.20** — Прибрати після згоди (`code/Todo.Core/TodoListViewModel.cs`)

```csharp
private async Task RemoveAsync(TodoItemViewModel item)
{
    var sure = await dialogs.ConfirmAsync("Прибрати справу?", item.Title, "Прибрати", "Лишити");
    if (!sure) return;

    Items.Remove(item);
    OnPropertyChanged(nameof(LeftText));
    if (Items.Count == 0) State = PageState.Empty;
}
```

![Рисунок 5.19 — Запитання перед видаленням](figures/todo-confirm.png){width=2.6in}

У тесті замість вікна стоїть об'єкт, який завжди відповідає «так» або завжди «ні».

### Хто все це з'єднує

**Лістинг 5.21** — Точка складання: порти, ViewModel, сторінки (`code/Todo.App/MauiProgram.cs`)

```csharp
public static MauiApp CreateMauiApp()
{
    var builder = MauiApp.CreateBuilder();
    builder.UseMauiApp<App>();

    var file = Path.Combine(FileSystem.AppDataDirectory, "todo.json");
    builder.Services
        .AddSingleton<ITodoStore>(new JsonTodoStore(file))
        .AddSingleton(TimeProvider.System)
        .AddSingleton<INavigator, ShellNavigator>()
        .AddSingleton<IDialogs, PageDialogs>()
        .AddTransient<TodoListViewModel>().AddTransient<TodoListPage>()
        .AddTransient<NewTodoViewModel>().AddTransient<NewTodoPage>();

    return builder.Build();
}
```

Сторінка просить ViewModel у конструкторі, ViewModel просить порти, контейнер роздає. Сховище одне на застосунок, `Singleton`. Сторінки й ViewModel `Transient`: форма, відкрита вдруге, має бути порожньою.

> **Типова помилка. Маршрут без реєстрації.** *Симптом:* виняток `unable to figure out route`. *Чому:* сторінки не названо в `Routing.RegisterRoute`. *Як виправити:* зареєструвати в `AppShell`, а назви маршрутів зібрати в сталі, щоб друкарську помилку знайшов компілятор.

## 5.9 Форми й перевірка

### Хто що перевіряє

| Де | Що перевіряє | Приклад |
|:------------------|:-------------------------------|:----------------------------|
| елемент | неможливе ввести не можна | `DatePicker` не знає 31 лютого |
| ViewModel | поле заповнене, довжина | «Напишіть, що треба зробити.» |
| сценарій | усе ще раз, для кожного клієнта | валідатор команди, лекція 3 |
| модель | правило | справу з минулим терміном не створити |

Таблиця 5.12 — Чотири місця перевірки

Перевірка у формі існує заради *швидкої підказки*. Вона не захищає: до сервера можна звернутися й без форми. Тому правила у ViewModel не переписують, лише найпростіше: порожньо, задовго.

### INotifyDataErrorInfo

> **Визначення 5.17. Сповіщення про помилки введення** (`INotifyDataErrorInfo`) — інтерфейс, за яким об'єкт повідомляє, що властивість має помилки, і віддає їх за її іменем.

Бібліотека дає готову основу, `ObservableValidator`. Правила записують атрибутами над властивістю.

**Лістинг 5.22** — Форма нової справи (`code/Todo.Core/NewTodoViewModel.cs`)

```csharp
public sealed partial class NewTodoViewModel(
    ITodoStore store, INavigator navigator, TimeProvider time) : ObservableValidator
{
    [ObservableProperty]
    [Required(ErrorMessage = "Напишіть, що треба зробити.")]
    [MaxLength(60, ErrorMessage = "Коротше: до 60 символів.")]
    public partial string Title { get; set; } = "";

    [ObservableProperty]
    public partial DateTime Due { get; set; } = time.GetLocalNow().Date;

    public string? TitleError => GetErrors(nameof(Title)).FirstOrDefault()?.ErrorMessage;

    partial void OnTitleChanged(string value)
    {
        ClearErrors(nameof(Title));
        OnPropertyChanged(nameof(TitleError));
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ValidateAllProperties();
        OnPropertyChanged(nameof(TitleError));
        if (HasErrors) return;

        await store.AddAsync(Title.Trim(), DateOnly.FromDateTime(Due));
        await navigator.BackAsync();
    }
}
```

![Рисунок 5.20 — Від дотику «Зберегти» до слів під полем](figures/formseq.png){width=6.0in}

MAUI сам не малює помилок, на відміну від WPF. Тому в нас є властивість `TitleError`, а на сторінці напис під полем:

**Лістинг 5.23** — Поле, помилка, кнопка (`code/Todo.App/Pages/NewTodoPage.xaml`)

```xml
<VerticalStackLayout Padding="16" Spacing="8">
    <Label Text="Що зробити" />
    <Entry Text="{Binding Title}" Placeholder="Купити каву" />
    <Label Text="{Binding TitleError}" TextColor="{StaticResource Danger}" FontSize="14" />

    <Label Text="До якого дня" />
    <DatePicker Date="{Binding Due}" Format="dddd, d MMMM" />

    <Button Text="Зберегти" Command="{Binding SaveCommand}" Margin="0,16,0,0" />
</VerticalStackLayout>
```

![Рисунок 5.21 — Форма: порожня і після спроби зберегти](figures/todo-form.png){width=4.6in}

### Коли показати й коли прибрати

Червоне поле, у яке ще не встигли нічого написати, ображає. Помилка, яка висить після виправлення, дратує. Дослідження форм [4] дають просте правило: *показувати після спроби зберегти або виходу з поля, прибирати з першою літерою виправлення*. Друге робить метод `OnTitleChanged`.

| Погано | Добре |
|:-----------------------------|:-----------------------------------|
| Помилка | Напишіть, що треба зробити. |
| Невірний формат | Потрібен номер із 10 цифр, як 067 123 45 67 |
| Поле обов'язкове | Без назви справу не знайти. Назвіть її. |
| Title is required | (мовою людини) |

Таблиця 5.13 — Тексти помилок

Кнопку «Зберегти» краще лишити живою: натиснувши її, людина дізнається, чого бракує. Сіра кнопка мовчить.

## 5.10 Тестування ViewModel

### Екран без екрана

Усе, що ми робили, мало одну приховану мету. `Todo.Core` не знає про MAUI, тож екран можна запустити просто в тесті: створити ViewModel, «натиснути» команду, подивитися на властивості.

**Лістинг 5.24** — Екран відкрили, справи з'явилися (`code/Todo.Tests/TodoListTests.cs`)

```csharp
public async Task Loaded_items_are_shown()
{
    var screen = Screen();

    await screen.LoadCommand.ExecuteAsync(null);

    screen.State.ShouldBe(PageState.Content);
    screen.Items.Select(i => i.Title).ShouldBe(["Купити хліб", "Здати лабораторну"]);
    screen.LeftText.ShouldBe("Лишилося: 2");
}
```

> **Визначення 5.18. Тестовий двійник** (test double) — об'єкт, який у тесті стоїть замість справжньої залежності й поводиться так, як нам треба [5].

**Лістинг 5.25** — Сховище, яке ламається на замовлення (`code/Todo.Tests/Fakes.cs`)

```csharp
public sealed class FakeStore(params TodoItem[] items) : ITodoStore
{
    private readonly List<TodoItem> _items = [.. items];

    public bool Broken { get; set; }

    public List<string> Searches { get; } = [];

    public Task<IReadOnlyList<TodoItem>> LoadAsync(CancellationToken ct = default) =>
        Broken
            ? throw new IOException("диск від'єднано")
            : Task.FromResult<IReadOnlyList<TodoItem>>(_items);

    public Task<TodoItem> AddAsync(string title, DateOnly? due, CancellationToken ct = default)
    {
        var item = new TodoItem(_items.Count + 1, title, due);
        _items.Add(item);
        return Task.FromResult(item);
    }

    public Task<IReadOnlyList<TodoItem>> SearchAsync(string text, CancellationToken ct = default)
    {
        Searches.Add(text);
        IReadOnlyList<TodoItem> found = [.. _items.Where(i => i.Title.Contains(text))];
        return Task.FromResult(found);
    }
}
```

Спробуйте-но на справжньому телефоні зламати файл рівно в мить відкриття екрана. У тесті це одне слово:

**Лістинг 5.26** — Зламане сховище стає зрозумілим текстом (`code/Todo.Tests/TodoListTests.cs`)

```csharp
public async Task Broken_store_becomes_an_error_with_words()
{
    _store.Broken = true;
    var screen = Screen();

    await screen.LoadCommand.ExecuteAsync(null);

    screen.State.ShouldBe(PageState.Error);
    screen.ErrorMessage.ShouldBe("Не вдалося прочитати справи. Спробуйте ще раз.");
}
```

### Час, яким керує тест

Пауза в пошуку триває 300 мілісекунд. Тест, який чекає по-справжньому, повільний, а на завантаженому комп'ютері ще й брехливий. Тому годинник теж передано ззовні:

**Лістинг 5.27** — Чотири літери за одну мить (`code/Todo.Tests/SearchTests.cs`)

```csharp
public async Task Store_is_asked_once_after_the_pause()
{
    var search = new SearchViewModel(_store, _clock);

    foreach (var text in new[] { "к", "ка", "кав" })
    {
        search.Text = text;
        _clock.Advance(TimeSpan.FromMilliseconds(100));       // людина набирає швидко
    }

    _store.Searches.ShouldBeEmpty();
    _clock.Advance(TimeSpan.FromMilliseconds(300));           // і зупинилася
    await search.Running;

    _store.Searches.ShouldBe(["кав"]);
    search.Found.ShouldHaveSingleItem().Title.ShouldBe("Купити каву");
}
```

`FakeTimeProvider` пересуває час, коли скаже тест. Усі сімнадцять перевірок виконуються за пів секунди.

### Що перевіряти, а що ні

![Рисунок 5.22 — Скільки яких перевірок у застосунку](figures/pyramid.png){width=5.0in}

| Варто | Не варто |
|:----------------------------------|:-----------------------------------|
| що показано після завантаження, у порожнечі, у разі помилки | що `[ObservableProperty]` викликає подію |
| коли кнопка вимкнена | колір і відступ |
| що відбувається після «ні» в діалозі | що Shell уміє відкривати сторінки |
| куди веде кнопка | внутрішні приватні методи |
| текст, який прочитає людина | кожен сеттер окремо |

Таблиця 5.14 — Перевіряємо поведінку, а не бібліотеку

> **Типова помилка. Тест, що повторює код.** *Симптом:* змінили назву приватного методу, упало двадцять тестів. *Як виправити:* тест говорить мовою екрана: «ввів, натиснув, побачив».

## Підсумок частини 1

Екран має двох авторів. View каже, *як* це виглядає, ViewModel каже, *що* це, і не знає, хто її слухає. З'єднують їх прив'язки, сповіщення і команди.

![Рисунок 5.23 — Уся частина на одному рисунку](figures/onepage.png){width=6.3in}

### Запитання для самоперевірки

1. Яке знання з файлу коду сторінки лишиться правдою для годинника або голосового помічника?
2. Якої стрілки немає на схемі MVVM і що це дає?
3. Назвіть чотири частини прив'язки `Text="{Binding Name}"`. Які з них не написано?
4. Чому кнопка в рядку списку не знаходить команди сторінки і як її туди довести?
5. Коли взяти конвертер, а коли властивість ViewModel?
6. Чому в події `PropertyChanged` немає нового значення?
7. Чим відрізняються сповіщення «список виріс» і «рядок змінився»?
8. Хто вимикає кнопку, коли `CanExecute` повертає «ні»? Коли він про це дізнається?
9. Що `AsyncRelayCommand` робить із подвійним дотиком?
10. Чому `.Result` на потоці екрана зупиняє застосунок назавжди?
11. Навіщо пошукові і пауза, і скасування?
12. Скільки комбінацій дають три прапорці? Скільки з них мають зміст?
13. Чому в маршруті передають ідентифікатор, а не об'єкт?
14. Коли показати помилку в полі, а коли прибрати?
15. Навіщо ViewModel отримує `TimeProvider`?

### Вправи

**А. За зразком**

1. Додайте лічильникові кнопку «Скинути», доступну, лише коли число більше за нуль. Спершу тест.
2. Додайте в список напис «Зроблено: 1 з 3». Де ще треба повідомити про зміну?
3. Знайдіть помилку: `public List<string> Tags { get; set; } = [];` прив'язано до списку, теги додаються, на екрані порожньо. Назвіть два способи виправити.

**Б. Самостійно**

4. **Відкрити справу.** Зробіть для `TodoPage` ViewModel, яка читає справу за ідентифікатором. Що показати, коли справи вже немає?
5. **Фільтр.** Перемикач «Лише незроблені». Чи звертатися до сховища ще раз? Обґрунтуйте.
6. **Незбережене.** Людина ввела назву й натиснула «Назад». Запитайте, чи відкинути. Напишіть тести на обидві відповіді.
7. **Скасувати видалення.** Замість запитання «Прибрати?» покажіть «Прибрано. Повернути?» на п'ять секунд. Керуйте часом у тесті.

**В. Дослідження**

8. Приберіть `x:DataType` зі сторінки списку й додайте тисячу справ. Чи відчутна різниця під час гортання? Виміряйте, а не вгадуйте.
9. Напишіть той самий екран за шаблоном MVP: презентер з інтерфейсом `ITodoView`. Порівняйте кількість коду й тестів.

# Частина 2. Практика: ViewModel GymBooking

Поняття ті самі й у тому самому порядку, лише замість списку справ справжня студія. Екрани вже зверстані (лекція 4), сценарії вже написані (лекція 3). Бракує середини: того, хто слухає людину, питає ядро й каже екранові, що показати.

| Поняття | Теорія | Практика | Що отримаємо |
|:-------------------------|:----|:-----|:-----------------------------|
| розділення, ролі, порти | 5.1 | 5.11 | проєкт без MAUI і сторож межі |
| прив'язка, сповіщення | 5.2, 5.3 | 5.12 | розклад показує справжні заняття |
| генератор, команди | 5.4, 5.5 | 5.13 | запис і скасування |
| стани, потоки | 5.6, 5.7 | 5.14 | екран завжди каже, що сталося |
| навігація, діалоги | 5.8 | 5.15 | карта з дванадцяти сторінок |
| гонитва, пауза, подвійний дотик | 5.6 | 5.16 | пошук, який не плутає |
| форми | 5.9 | 5.17 | помилка біля свого поля |
| тести | 5.10 | 5.18 | екрани перевірено без телефона |

Таблиця 5.15 — Поняття теорії та місце, де ми їх застосуємо

> **Код частини 2.** Маленькі приклади лежать у `code/lab` (по файлу на крок, з тестами), решта лістингів узята з `src/GymBooking.Presentation` і `src/GymBooking.Maui`.

## 5.11 Проєкт Presentation

Марина торкається дня в стрічці, і нічого не стається. Екран гарний, як вітрина, і такий самий неживий. Почнемо з питання, де житиме той, хто відповідатиме.

### Де ми зупинилися

У лекції 4 сторінка розкладу брала заняття з класу `SampleDay`: три вигадані рядки. Вона вже питала `{Binding Sessions}` і `{Binding DayHeading}`, лише відповідала їй декорація. Тепер на місце декорації стане ViewModel, а розмітка не зміниться.

![Рисунок 5.24 — Сторінка та сама, відповідає інший об'єкт](figures/swap.png){width=6.2in}

Створимо для ViewModel окремий проєкт. Він посилається на `Application` і не посилається на MAUI.

```bash
dotnet new classlib -n GymBooking.Presentation -o src/GymBooking.Presentation
dotnet add src/GymBooking.Presentation reference src/GymBooking.Application
dotnet add src/GymBooking.Presentation package CommunityToolkit.Mvvm
dotnet add src/GymBooking.Maui reference src/GymBooking.Presentation
```

Чи не простіше покласти ViewModel у проєкт MAUI? Простіше. Але тоді ніхто не помітить, як у ній з'явиться `Color`, а тести вимагатимуть емулятора. Окремий проєкт перетворює домовленість на помилку компіляції.

### Ролі на екрані розкладу

Розберімо визначення. *View* — сторінка з розміткою. *ViewModel* — стан і дії екрана. *Model* у нашому застосунку це не клас із даними, а все ядро: сценарії й домен за ними. *Декларативно прив'язане* означає, що в розмітці написано, *що* показувати, а переносить значення бібліотека. Останнє речення визначення є найважливішим: стрілки в коді від ViewModel до сторінки немає взагалі.

Рисунок 5.25 показує ці ролі на прикладі розкладу. Простежте стрілки: від сторінки до ViewModel, далі до сценарію, і жодної назад.

![Рисунок 5.25 — Ролі MVVM на екрані розкладу](figures/g6-3.png){width=4.6in}

Стрілка «прив'язки» на рисунку не є викликом методу, який ми пишемо. Її обслуговує рушій прив'язок: коли користувач торкається кнопки, рушій викликає команду ViewModel; коли ViewModel змінює властивість і сповіщає про це, рушій перечитує значення і оновлює елемент керування. Решта стрілок — звичайні виклики C#. Ця асиметрія пояснює, чому ViewModel можна тестувати без MAUI: тест сам грає роль рушія прив'язок, викликаючи команди і читаючи властивості.

### Що екран знає про студію

У лекції 3 ми розклали GymBooking на концентричні шари: домен у центрі, сценарії навколо нього, а інфраструктура і користувацький інтерфейс на зовнішньому колі. Зовнішнє коло неоднорідне. Інфраструктура адаптує ядро до бази даних і годинника, а інтерфейс адаптує його до людини. Обидва є адаптерами, але адаптер для людини має особливості: він тримає стан, який існує лише поки відкритий екран, реагує на дотики, клавіатуру і поворот телефона, і повинен залишатися чуйним, поки ядро виконує повільну операцію.

> **Визначення 5.19. Шар представлення** (presentation layer) — частина застосунку, яка перетворює результати сценаріїв на дані для показу, а дії користувача — на виклики сценаріїв, і зберігає стан взаємодії (що зараз завантажується, що введено у форму, яка помилка показана), не беручи на себе жодного бізнес-правила.


Визначення навмисне містить заперечення. Бізнес-правило «на заняття не можна записатися двічі» має одну домівку — агрегат `ClassSession` (лекція 1). Якщо екран перевіряє його сам, щоб приховати кнопку, у застосунку з'являється друга копія правила, і рано чи пізно вони розійдуться. Шар представлення може *показати* наслідок правила (кнопка «Записати клієнта» не видима для скасованого заняття), але *вирішує* ядро: команду `BookSession` однаково відхилить домен, навіть якщо кнопку хтось покаже помилково.


![Рисунок 5.26 — Місце шару представлення в застосунку](figures/g6-5.png){width=5.2in}

Стрілки на рисунку 5.26 — це посилання між проєктами. Maui посилається на Presentation, бо сторінки прив'язуються до ViewModel, і на Infrastructure, бо корінь композиції реєструє адаптери. Presentation посилається лише на Application: усе, що ViewModel отримує від ядра, проходить через сценарії. Пунктиром показано залежність, якої не повинно бути: ViewModel, що звертається до агрегата чи репозиторію напряму.

Щоб відчути, від чого ця будова захищає, згадайте прототип колеги з лекції 3. Там обробник кнопки в коді сторінки сам відкривав базу, сам перевіряв правило, сам показував діалог і сам переходив далі. Такий екран неможливо перевірити без телефона, те саме правило мусить повторитися на кожній сторінці, де є схожа кнопка, а конфлікт двох змін закриває застосунок. Кожна з наступних розділів забирає у сторінки одну з цих справ.

У GymBooking шар представлення розділено на два проєкти. Таблиця 5.16 показує, як між ними розподілено обов'язки.


| Обов'язок | Presentation | Maui | Application |
|:----------|:----------|:--------|:----------|
| Що показати на екрані розкладу | так: `ScheduleViewModel` формує картки | ні | дає `SessionSummaryDto` |
| Як це виглядає (колір, відступи, шрифт) | ні | так: стилі й XAML  | ні |
| Що робити після натискання «Записати» | так: команда `PickCommand` | лише передає дотик | виконує `BookSession` |
| Чи можна записати клієнта | ні | ні | так: домен через сценарій |
| Текст помилки «Клієнт уже записаний» | показує поруч із полем або в діалозі | малює | формулює домен |
| Перехід на інший екран | вирішує куди: `Routes.SessionDetails`  | виконує: Shell | ні |
| Українські відмінки й формат дат | так: `StudioFormat` | ні | ні |
| Час «зараз» | бере з `TimeProvider` | ні | ні |

Таблиця 5.16 — Розподіл обов'язків між Presentation, Maui і Application

Лінія між Presentation і Maui проходить по питанню «чи можна це перевірити звичайним модульним тестом». Рішення «після вдалого запису показати повідомлення і повернутися назад» — поведінка, і її легко перевірити без телефона. Рішення «повідомлення — це Toast Android унизу екрана» — деталь платформи, і її перевіряють очима.


Розділ інтерфейсу на тестовану і нетестовану частини має назву в літературі.

> **Визначення 5.20. Скромний об'єкт** (Humble Object) — шаблон, за яким код, що важко тестувати (бо він залежить від інтерфейсу, мережі чи апаратури), зводять до мінімуму, а всю логіку, яку варто тестувати, переносять в окремий об'єкт без таких залежностей [5]. Роберт Мартін розглядає цей шаблон як основний спосіб провести межу архітектури через інтерфейс користувача [6].

У GymBooking скромні об'єкти — сторінки XAML і їхні класи code-behind. Code-behind кожної сторінки складається з одного рядка: конструктор приймає ViewModel і передає її базовому класу. Уся поведінка живе у ViewModel, яка не посилається на жоден тип MAUI. На рисунку 5.26 це той прямокутник, у якому немає жодного рішення, а є лише вигляд.


Таблиця 5.17 проводить крізь проєкт Presentation, а таблиця 5.18 показує, що ця лекція змінює в усьому рішенні.

| Тека або файл | Вміст |
|:----------|:------------------|
| Services/ | Порти інтерфейсу, `ScopedSender`, маршрути `Routes`, `DemoStudioSeeder` |
| Formatting/ | `StudioFormat` (дати, час, множина українською), `PhoneFormat` |
| Forms/ | `FieldErrors`: відображення кодів помилок на поля форми |
| ViewModels/ViewModelBase.cs  | Стан екрана, завантаження, виконання дій, обробка конфлікту |
| ViewModels/IPageLifecycle.cs | Контракт «сторінка з'явилася» |
| ViewModels/Startup/ | Екран запуску |
| ViewModels/Schedule/ | Розклад, картка заняття, нове заняття, елементи списків |
| ViewModels/Members/ | Клієнти, вибір клієнта, картка клієнта, реєстрація, абонемент |
| ViewModels/Studio/ | Вкладка «Студія», новий тренер, новий зал |
| `DependencyInjection.cs` | `AddPresentation()` |

Таблиця 5.17 — Структура проєкту `GymBooking.Presentation`

| Проєкт | Що додано або змінено | Навіщо |
|:----------|:----------------|:--------------|
| `GymBooking.Application` | Запити `SearchMembers`, `GetMemberProfile`, `GetStudioResources` | Екранам потрібні дані, яких не давали сценарії лекції 3: пошук клієнтів, профіль, списки тренерів і залів для форми |
| `GymBooking.Infrastructure` | `StudioTimeProvider`, `StudioTimeZone.Resolve()` | Годинник студії в часовому поясі Києва незалежно від налаштувань телефона |
| `GymBooking.Presentation` | 12 ViewModels, `ViewModelBase`, порти `ISender`, `INavigator`, `IDialogService`, `IErrorReporter`, `IAppInitializer`, маршрути, форматування, демонстраційні дані | Уся поведінка екранів без жодної залежності від MAUI |
| `GymBooking.Maui` | Токени кольорів, стилі, елементи `StatePanel` і `FormField`, конвертери, 12 сторінок, Shell, адаптери портів | Зовнішній вигляд і платформна частина |
| `GymBooking.Presentation.Tests` | 69 тестів ViewModels з фейками | Перевірка поведінки екранів без емулятора |
| `GymBooking.Infrastructure.Tests` | Тести кореня композиції і демонстраційних даних | Перевірка, що справжній контейнер збирає кожну ViewModel |
| `GymBooking.ArchitectureTests` | Правило «ViewModel бачить лише DTO» на рівні IL | Захист межі між Presentation і доменом |
| tools/contrast-check.py | Перевірка контрасту кольорових пар | Крок CI, що не пропускає нечитабельні кольори |

Таблиця 5.18 — Код лекції 5 за проєктами рішення

### Межа «ViewModel бачить лише DTO»

Presentation не може зовсім не знати домену. Команда `BookSession` повертає `Result<BookingOutcome>`, де `BookingOutcome` — доменний тип (клієнта записано або поставлено в лист очікування на позицію N). Сценарій `ScheduleSession` повертає `ClassSessionId`. Ці типи — частина мови контракту між екраном і ядром: їх неможливо замінити рядками без втрати значення. Таблиця 5.19 фіксує межу.


| Категорія | Приклади | Доступні у ViewModel | Чому |
|:--------|:----------|:------|:--------------|
| DTO запитів | `SessionSummaryDto`, `MemberSummaryDto`, `AttendeeDto` | так | Спеціально створені для читання, незмінні записи |
| Команди і запити | `BookSession`, `GetSchedule` | так | Єдиний спосіб попросити ядро щось зробити |
| Строго типізовані ідентифікатори | `ClassSessionId`, `MemberId` | так | Незмінні значення без поведінки, повертаються командами |
| Result, `Error` | `Result<MemberId>`, `Error("BR-13", …)` | так | Контракт успіху і невдачі сценарію |
| Результати команд | `BookingOutcome.Waitlisted(2)` | так | Відповідь ядра, яку екран мусить пояснити людині |
| Перелічення статусів у DTO | `SessionStatus`, `AttendeeStatus` | так | Частина DTO |
| Сутності й агрегати | `ClassSession`, Member, Membership | ні | Їхні методи змінюють стан в обхід транзакції, outbox і перевірок сценарію |
| Value object | `PhoneNumber`, `SessionTitle`, `Capacity` | ні | Їхня перевірка — справа сценарію; ViewModel передає сирі рядки й числа |
| Репозиторії й одиниця роботи | `IMemberRepository`, `IUnitOfWork` | ні | Доступ до даних в обхід сценаріїв |

Таблиця 5.19 — Типи ядра, доступні і недоступні шару представлення

Найцікавіший рядок присвячено value object. Чому б формі реєстрації не викликати `PhoneNumber.Create(Phone)` і не показати помилку одразу, ще до натискання «Зареєструвати»? Бо тоді правило формату телефону існує у двох місцях: у формі як миттєва перевірка і в сценарії `RegisterMember` як обов'язкова. Якщо сценарій колись почне перевіряти ще й унікальність, форма про це не знатиме. У GymBooking форма надсилає рядок як є, а помилку з кодом `Membership.Phone` сценарій повертає за мілісекунди: база локальна, і різниці в швидкості людина не помітить. Для мережевого застосунку компроміс інший, і ми повернемося до нього в розділі 5.17.

### Робимо: сторож межі

Правило, яке ніхто не перевіряє, проживе до першого поспіху. Додамо до нього сторожа.

У лекції 3 напрям залежностей між шарами перевіряли архітектурні тести на бібліотеці `NetArchTest`. Правило з таблиці 5.19 тонше: Presentation *може* посилатися на домен, але лише на частину його типів. Перелічувати заборонені типи вручну небезпечно, бо наступний новий агрегат потрапить у список лише тоді, коли хтось про це згадає. Тому тест обчислює множину заборонених типів за їхньою *природою* (лістинг 5.28).


**Лістинг 5.28** — Архітектурний тест «ViewModel бачить лише DTO» (`tests/GymBooking.ArchitectureTests/PresentationBoundaryTests.cs`)

```csharp
    private static readonly HashSet<string> ForbiddenDomainTypes = DomainAssembly.Reference.GetTypes()
        .Where(t => IsEntity(t) || IsRepository(t) || IsValueObject(t))
        .Select(t => t.FullName!)
        .ToHashSet(StringComparer.Ordinal);

    [Fact]
    public void Forbidden_set_is_not_empty()
    {
        // Захист від тесту, який завжди проходить: якщо правило відбору зламається,
        // множина стане порожньою і головний тест нічого не перевірятиме.
        ForbiddenDomainTypes.ShouldContain("GymBooking.Domain.Scheduling.ClassSession");
        ForbiddenDomainTypes.ShouldContain("GymBooking.Domain.Membership.IMemberRepository");
        ForbiddenDomainTypes.ShouldContain("GymBooking.Domain.Membership.PhoneNumber");
        ForbiddenDomainTypes.ShouldNotContain("GymBooking.Domain.Scheduling.ClassSessionId");
    }

    [Fact]
    public void View_models_use_only_dtos_and_identifiers()
    {
        // HaveDependencyOnAny порівнює повні імена типів, тож заборона ClassSession
        // не зачіпає дозволений ClassSessionId.
        var result = Types.InAssembly(PresentationAssembly.Reference)
            .ShouldNot().HaveDependencyOnAny([.. ForbiddenDomainTypes])
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            "Presentation звертається до сутностей, об'єктів-значень або репозиторіїв: " +
            string.Join(", ", result.FailingTypeNames ?? []));
    }

    private static bool IsEntity(Type type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(Entity<>))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsRepository(Type type) => type.IsInterface && type.Name.EndsWith("Repository", StringComparison.Ordinal);

    /// <summary>Об'єкт-значення в нашому коді має фабрику <c>static Result&lt;T&gt; Create(...)</c>.</summary>
    private static bool IsValueObject(Type type) => type
        .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
        .Any(m => m.Name == "Create" && m.ReturnType == typeof(Result<>).MakeGenericType(type));
}
```

Тест `Forbidden_set_is_not_empty` захищає від класичної пастки архітектурних тестів: якщо умова відбору зламається (наприклад, базовий клас перейменують), множина стане порожньою, і головний тест проходитиме завжди, нічого не перевіряючи. Перевірка трьох конкретних імен робить таку поломку видимою.

Окремо треба переконатися, що інструмент порівнює імена точно. Якби `HaveDependencyOnAny` порівнював їх за префіксом, заборона `ClassSession` зачепила б і дозволений `ClassSessionId`. Ми перевірили це пробними тестами на версії `NetArchTest` 1.3.2 (таблиця 5.20): правило з неповним ім'ям `ClassSessio` нічого не знаходить, а з ім'ям `ClassSessionId` знаходить два класи, які справді його використовують. Отже, порівняння точне, і тест можна писати вбудованими засобами бібліотеки.


| Ім'я в правилі | Результат | Типи, що порушили правило |
|:--------------|:------|:------------|
| `GymBooking.Domain.Scheduling.ClassSession` | успіх | немає |
| `GymBooking.Domain.Scheduling.ClassSessio` | успіх | немає (префікс не враховується) |
| `GymBooking.Domain.Scheduling.ClassSessionId` | невдача | `NewSessionViewModel`, `DemoStudioSeeder` |
| `GymBooking.Domain.Membership.PhoneNumber` | успіх | немає |
| те саме після додавання класу з викликом `PhoneNumber.Create` | невдача | пробний клас |

Таблиця 5.20 — Пробні запуски правила `ShouldNot().HaveDependencyOn(name)` для Presentation

Останній рядок — перевірка самого тесту. Корисна звичка для кожного архітектурного правила: один раз навмисно порушити його і переконатися, що тест справді червоніє. Тест, який ніколи не бачили червоним, нічого не доводить.


Подивімося, який вигляд має картка заняття в застосунку. Вона не є `ClassSession`: це готові до показу рядки, зроблені з DTO.

**Лістинг 5.29** — Картка заняття: DTO перетворено на тексти (`src/GymBooking.Presentation/ViewModels/Schedule/SessionCardViewModel.cs`)

```csharp
public sealed class SessionCardViewModel
{
    public SessionCardViewModel(SessionSummaryDto dto, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(dto);
        Id = dto.Id;
        Title = dto.Title;
        TimeRange = time.TimeRange(dto.Start, dto.End);
        StartTime = time.ToStudio(dto.Start).ToString("HH:mm", StudioFormat.Culture);
        Details = $"{dto.TrainerName}, {dto.HallName}";
        Occupancy = $"{dto.Occupied} з {dto.Capacity}";
        Capacity = dto.Capacity;
        Occupied = dto.Occupied;
        Badge = BadgeOf(dto);
        BadgeText = Badge switch
        {
            SessionBadge.Open => $"Вільно: {StudioFormat.Plural(dto.Capacity - dto.Occupied, "місце", "місця", "місць")}",
            SessionBadge.Full => dto.Waitlisted > 0 ? $"Повне, у черзі {dto.Waitlisted}" : "Повне",
            SessionBadge.InProgress => "Іде зараз",
            SessionBadge.Completed => "Завершено",
            SessionBadge.Cancelled => "Скасовано",
            _ => string.Empty,
        };
        AccessibleDescription = $"{Title}, {TimeRange}, {dto.TrainerName}, {dto.HallName}. {BadgeText}. Записано {Occupancy}.";
```

Зауважте: клас не реалізує `INotifyPropertyChanged`. Картка незмінна, після кожного завантаження розклад отримує нові картки. Повідомляти має той, хто змінюється, а змінюється тут список, а не його рядки.

**Що маєте побачити.** `dotnet run` у теці `lab` показує 29 пройдених тести. Закоментуйте рядок (3) у `CardByHand`: впаде `Card_with_notification_updates_the_label`, і повідомлення скаже, що на екрані «Вільно: 1».

**Підсумок.** Екран не стежить за даними, він слухає сповіщення. ViewModel зберігає стан і дії, не знає про сторінку і бачить ядро лише крізь сценарії та DTO. Залишилася дрібна незручність: сорок рядків коду заради одного числа.

### Порти екрана

`ISender` не єдина послуга, яку ViewModel просить ззовні.

ViewModel розкладу сама не вміє ні звертатися до бази, ні показати діалог, ні відкрити інший екран. Усе це роблять зовнішні по відношенню до неї системи, і в лекції 3 для таких випадків ми ввели порти і адаптери. Шар представлення використовує той самий прийом у меншому масштабі.

> **Визначення 5.21. Порт інтерфейсу користувача** — інтерфейс, оголошений у шарі Presentation, який описує потрібну ViewModel послугу зовнішнього світу (навігацію, діалог, звернення до сценаріїв) в термінах застосунку, а не конкретної платформи. Реалізацію порту (адаптер) надає проєкт MAUI, а в тестах — фейк.

Таблиця 5.21 перелічує порти `GymBooking.Presentation` і їхні реалізації.


| Порт | Призначення | Адаптер у MAUI | Фейк у тестах | Час життя |
|:--------|:------------|:----------|:----------|:------|
| `ISender` | Надіслати команду або запит до ядра | `ScopedSender` (у Presentation) | `FakeSender` | `Singleton` |
| `INavigator` | Перейти за маршрутом, повернутися | `ShellNavigator` | `FakeNavigator` | `Singleton` |
| `IDialogService`  | Повідомити, запитати підтвердження, запитати текст | `MauiDialogService` | `FakeDialogs` | `Singleton` |
| `IErrorReporter`  | Зафіксувати неочікувану помилку | `LoggerErrorReporter` | `FakeErrorReporter` | `Singleton` |
| `IAppInitializer` | Підготувати застосунок під час запуску | `MauiAppInitializer` | делегат у тесті | `Transient` |
| `TimeProvider` | Поточний час і часовий пояс студії | `StudioTimeProvider` (Infrastructure) | `StudioClock` | `Singleton` |

Таблиця 5.21 — Порти шару представлення, адаптери і фейки

Останній рядок — стандартний клас .NET, а не наш інтерфейс, але він відіграє ту саму роль. Розклад усе визначає за часом студії: який день «сьогодні», чи заняття вже триває, чи скасування вважатиметься пізнім. Телефон адміністратора може бути налаштований на будь-який пояс, тому Infrastructure реєструє `StudioTimeProvider` з поясом Києва, а тести підставляють годинник, зупинений на понеділку о 09:00.


Два останні порти потрібні для надійності. `IErrorReporter` ховає від ViewModel, куди потрапляє помилка. Зараз адаптер пише її в журнал через джерело повідомлень `[LoggerMessage]`, що теж є генератором коду. У лекції 7 журнал почне писати у файл, яким адміністратор зможе поділитися, і жодна ViewModel при цьому не зміниться.

### Скільки живе контекст бази

Є друга причина не давати ViewModel диспетчер напряму.

У лекції 3 сценарії викликалися через `IDispatcher`. Чому б ViewModel не отримати його напряму? Відповідь — у часі життя. Диспетчер залежить від обробників, ті — від репозиторіїв і одиниці роботи, а вони — від `DbContext`, зареєстрованого з часом життя `Scoped`. У веб-застосунку область залежностей відкриває сам ASP.NET Core на кожен HTTP-запит. У мобільному застосунку запитів немає, і той, хто створює ViewModel з кореневого контейнера, отримує всі її залежності на весь час життя екрана.

> **Визначення 5.22. Захоплена залежність** (captive dependency) — ситуація, у якій сервіс із коротшим задуманим часом життя (`Scoped`) потрапляє в сервіс із довшим (`Singleton` або довгоживучий `Transient`) і живе стільки, скільки його власник [7].


Маленький приклад із замінником контексту, який, як і трекер змін EF Core, пам'ятає прочитане:

**Лістинг 5.30** — Контекст, який пам'ятає вчорашнє (`code/lab/Step4_Lifetimes.cs`)

```csharp
public sealed class StudioContext : IDisposable
{
    private int? _tracked;

    public static int FreeInDatabase { get; set; }

    public bool Disposed { get; private set; }

    public int ReadFree() => _tracked ??= FreeInDatabase;

    public void Dispose() => Disposed = true;
}

/// <summary>Помилка: екран узяв контекст собі і тримає його, доки відкритий.</summary>
public sealed class ScreenWithContext(StudioContext context)
{
    public int Free => context.ReadFree();
}

/// <summary>Правильно: екран просить область на кожну операцію.</summary>
public sealed class ScreenWithScopes(IServiceScopeFactory scopes)
{
    public int Free
    {
        get
        {
            using var scope = scopes.CreateScope();
            return scope.ServiceProvider.GetRequiredService<StudioContext>().ReadFree();
        }
    }
}

public class LifetimeTests
{
    [Fact]
    public void Screen_that_keeps_the_context_shows_yesterday()
    {
        StudioContext.FreeInDatabase = 3;
        using var provider = Services().BuildServiceProvider();
        var captive = provider.GetRequiredService<ScreenWithContext>();
        var scoped = provider.GetRequiredService<ScreenWithScopes>();
        captive.Free.ShouldBe(3);
        scoped.Free.ShouldBe(3);

        StudioContext.FreeInDatabase = 0;         // місця розібрали

        captive.Free.ShouldBe(3);                 // полонений контекст пам'ятає старе
        scoped.Free.ShouldBe(0);
```

![Рисунок 5.27 — Час життя ViewModel і контексту бази](figures/g6-16.png){width=6in}

Угорі рисунка 5.27 показано неправильний варіант: у ньому один контекст обслуговує всі три операції. У лекції 2 ми перевірили пробним тестом, що такий контекст після повторного запиту повертає вже відстежуваний об'єкт зі старими значеннями (identity resolution), а нова область бачить свіжі дані. Додайте до цього зростання трекера змін протягом довгої роботи екрана і те, що `DbContext` не дозволяє двох операцій одночасно, а в MVVM два завантаження легко накладаються (розділ 5.16). Результат — помилки, що з'являються нерегулярно і лише на пристрої.

Правильний варіант реалізує порт `ISender` (лістинг 5.31). Він має ті самі три методи, що й `IDispatcher`, але для кожного повідомлення створює власну область залежностей.


**Лістинг 5.31** — Одна операція, одна область залежностей (`src/GymBooking.Presentation/Services/ScopedSender.cs`)

```csharp
public sealed class ScopedSender(IServiceScopeFactory scopes) : ISender
{
    public async Task<Result> SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync(command, cancellationToken);
    }

    public async Task<Result<TResult>> SendAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand<TResult>
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>()
            .SendAsync<TCommand, TResult>(command, cancellationToken);
    }

    public async Task<Result<TResult>> QueryAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
        where TQuery : IQuery<TResult>
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>()
            .QueryAsync<TQuery, TResult>(query, cancellationToken);
    }
}
```

`ScopedSender` зареєстровано як `Singleton`, і це безпечно: він залежить лише від фабрики областей, яка сама є `Singleton`, і не тримає жодного стану між викликами. Назва порту запозичена з поширених бібліотек посередника, але сама бібліотека нам не потрібна: уся реалізація займає тридцять рядків.

Таблиця 5.22 зводить час життя сервісів, з якими працює шар представлення.


| Сервіс | Час життя | Чому |
|:--------------|:------|:----------------|
| `AppShell`, адаптери портів, `ScopedSender`, `TimeProvider` | `Singleton` | Без стану або з одним станом на весь застосунок |
| Сторінки і ViewModels | `Transient` | Кожне відкриття екрана починається з чистого стану |
| `DbContext`, репозиторії, одиниця роботи, обробники, диспетчер | `Scoped` | Живуть одне повідомлення всередині області `ScopedSender` |
| `DatabaseInitializer` | `Scoped` | Тримає контекст бази; викликається в окремій області під час запуску |

Таблиця 5.22 — Час життя сервісів у мобільному застосунку

`Transient`-сторінки мають помітний наслідок для вкладок Shell. Сторінку вкладки Shell створює один раз і тримає, тож ViewModel розкладу фактично живе весь час роботи застосунку. Сторінки, відкриті за маршрутом (картка заняття, форми), створюються заново при кожному переході. Саме для довгоживучих ViewModels вкладок область на повідомлення найважливіша.

## 5.12 ViewModel розкладу

Проєкт порожній, межі розставлено. Перша ViewModel відповідає за екран, який відкривають найчастіше. Спершу подивимося, як напис узагалі дізнається про зміну.

### Напис зсередини: прив'язка у двадцяти рядках

Лічильник із розділу 5.3 мовчав, і екран не оновлювався. Повторімо це на картці заняття, але тепер напишемо й другу половину: сам напис, який слухає. Візьмімо клас із числом вільних місць і текстом, який із цього числа обчислюється.

**Лістинг 5.32** — Картка, яка змінюється мовчки (`code/lab/Step1_Silent.cs`)

```csharp
namespace GymBooking.Screens.Lab.Step1;

/// <summary>Картка заняття, яка вміє змінитися, але нікому про це не каже.</summary>
public sealed class SilentCard
{
    public int Free { get; private set; } = 1;

    public string FreeText => $"Вільно: {Free}";

    public void Book() => Free--;
}
```

З погляду C# тут усе правильно: після `Book()` властивість `FreeText` поверне «Вільно: 0». Але хто її прочитає? Напис на екрані є окремим об'єктом. Він отримав текст один раз, коли сторінка з'явилася, і зберіг копію. Щоб копія оновилася, хтось має сказати написові: «перечитай».

Напишімо сам напис. Бібліотека екранів робить це за нас, але двадцять рядків власного коду пояснять механізм краще за будь-яку схему:

**Лістинг 5.33** — Напис і «рушій прив'язки» у двадцяти рядках (`code/lab/Step1_TinyLabel.cs`)

```csharp
using System.ComponentModel;

namespace GymBooking.Screens.Lab.Step1;

/// <summary>
/// Напис на екрані й «рушій прив'язки» в двадцяти рядках. Робить те саме, що MAUI:
/// читає властивість один раз і перечитує її, лише коли джерело повідомило про зміну.
/// </summary>
public sealed class TinyLabel
{
    private readonly object _source;
    private readonly string _property;

    public TinyLabel(object source, string property)
    {
        (_source, _property) = (source, property);
        Read();

        if (source is INotifyPropertyChanged observable)
        {
            observable.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == _property)
                {
                    Read();
                }
            };
        }
    }

    public string Text { get; private set; } = "";

    public int Reads { get; private set; }

    private void Read()
    {
        Text = (string)_source.GetType().GetProperty(_property)!.GetValue(_source)!;
        Reads++;
    }
}
```

Конструктор читає властивість один раз. Далі він ставить запитання: чи вміє джерело повідомляти про зміни? Якщо так, напис підписується на подію `PropertyChanged` і перечитує свою властивість, коли в події названо саме її ім'я. Якщо не вміє, напис лишається зі старим текстом назавжди. Опитувати джерело щосекунди було б і дорого, і повільно, тож MAUI цього не робить.

Тест показує несправність у чистому вигляді:

**Лістинг 5.34** — Дані правильні, а на екрані старий напис (`code/lab/Step1_Tests.cs`)

```csharp
public void Silent_card_leaves_the_old_text_on_the_screen()
{
    var card = new SilentCard();
    var label = new TinyLabel(card, nameof(card.FreeText));

    card.Book();

    card.FreeText.ShouldBe("Вільно: 0");     // дані правильні
    label.Text.ShouldBe("Вільно: 1");        // а на екрані старий напис
}
```

### Картка, яка говорить

Отже, картка мусить уміти казати «я змінилася». Для цього в .NET є стандартна домовленість.

> **Нагадування, розділ 5.3.** *Сповіщення про зміну* — подія, якою об'єкт повідомляє, що значення його властивості стало іншим, і називає цю властивість. У .NET його описує інтерфейс `INotifyPropertyChanged` з подією `PropertyChanged`.

У визначенні важливі два слова. *Повідомляє*: об'єкт не знає, хто слухає, і чи слухає хтось узагалі. *Називає*: у події немає нового значення, лише ім'я; хто почув, той прочитає сам. Побутова аналогія: дзвінок у школі не розповідає, що далі в розкладі, він лише каже «час змінився», а розклад кожен дивиться сам.

**Лістинг 5.35** — Та сама картка зі сповіщенням (`code/lab/Step1_CardByHand.cs`)

```csharp
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace GymBooking.Screens.Lab.Step1;

/// <summary>Та сама картка, яка про зміну повідомляє.</summary>
public sealed class CardByHand : INotifyPropertyChanged
{
    private int _free = 1;

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Free
    {
        get => _free;
        private set
        {
            if (_free == value)
            {
                return;                              // (1) без змін, отже без події
            }

            _free = value;
            OnPropertyChanged();                     // (2) ім'я «Free» підставить компілятор
            OnPropertyChanged(nameof(FreeText));     // (3) напис обчислюється з Free
        }
    }

    public string FreeText => $"Вільно: {Free}";

    public void Book() => Free--;

    public void BookAndForget() => _free--;          // помилка: змінили поле, а не властивість

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
```

Три позначені місця варті уваги, бо кожне є джерелом типової помилки.

1. Перевірка рівності перед присвоєнням. Без неї кожен запис того самого значення змушував би екран перемальовуватися, а двобічна прив'язка поля введення могла б ганяти те саме значення по колу: елемент записав, ViewModel сповістила, елемент перечитав і записав знову. MAUI такі цикли розриває сам, але зайві події однаково спричиняють зайве перемальовування.
2. Атрибут `[CallerMemberName]` підставляє ім'я властивості під час компіляції. Рядок `"Free"`, набраний руками, після перейменування властивості мовчки перестав би працювати: рушій не скаржиться на невідомі імена.
3. `FreeText` не має власного сеттера, тому сам про себе не повідомить. Це мусить зробити властивість, від якої він залежить. Забута залежна властивість — найчастіша причина скарги «на екрані старий текст, хоча в налагоджувачі нове значення».

Рисунок 5.28 показує весь шлях від дотику до нового напису.

![Рисунок 5.28 — Від дотику до нового напису](figures/g6-2.png){width=5.4in}

> **Як читати цю діаграму.** Діаграма послідовності UML: час іде згори вниз, стовпчик належить одному учасникові. Суцільна стрілка означає виклик, пунктирна — відповідь або подію. Зверніть увагу на дві пунктирні стрілки від ViewModel: вона нікого не викликає, лише повідомляє. Прочитати нове значення вирішує рушій прив'язок.

<!-- -->

> **Поясніть своїми словами.** У події немає нового значення. Чому це не вада, а перевага, якщо напис «Вільно: 0» залежить і від числа місць, і, наприклад, від мови застосунку?

<!-- -->

> **Типова помилка. Змінити поле замість властивості.**
>
> Усередині класу легко написати `_free--` замість `Free--`. Дані зміняться, сеттер не спрацює, події не буде. Симптом: у налагоджувачі правильне значення, на екрані старе; після повернення на сторінку все «саме виправляється», бо вона читає властивості заново. Метод `BookAndForget` у лістингу 5.35 робить саме це, а тест `Changing_the_field_directly_is_silent` фіксує наслідок.
>
> *Як виправити.* Усередині класу теж користуйтеся властивістю. З генератором коду з розділу 5.13 помилка зникає сама: окремого поля просто немає.

### Робимо: стан розкладу

Випишімо, що видно на екрані розкладу, і поставмо поруч властивість.

| Що видно | Властивість | Хто змінює |
|:-----------------------------|:---------------------|:--------------------------|
| «П'ятниця, 25 грудня» | `DayHeading` | обчислюється з `SelectedDay` |
| стрічка днів | `Days` | створюється один раз |
| жовтий диск | `IsSelected` у кожного дня | вибір дня |
| «Ще можна записатися» увімкнено | `OnlyOpenForBooking` | кнопка фільтра |
| заняття | `Sessions` | завантаження |
| «На цей день занять немає» | `State`, `EmptyMessage` | завантаження |

Таблиця 5.23 — Екран розкладу мовою властивостей

**Лістинг 5.36** — Стан екрана розкладу (`src/GymBooking.Presentation/ViewModels/Schedule/ScheduleViewModel.cs`)

```csharp
public ObservableCollection<DayChipViewModel> Days { get; }

[ObservableProperty]
[NotifyPropertyChangedFor(nameof(DayHeading))]
public partial DayChipViewModel SelectedDay { get; set; }

[ObservableProperty]
[NotifyPropertyChangedFor(nameof(EmptyMessage))]
public partial bool OnlyOpenForBooking { get; set; }

[ObservableProperty]
public partial IReadOnlyList<SessionCardViewModel> Sessions { get; set; } = [];

[ObservableProperty]
public partial bool IsRefreshing { get; set; }

/// <summary>«Понеділок, 1 лютого» з великої літери.</summary>
public string DayHeading
{
    get
    {
        var text = StudioFormat.LongDay(SelectedDay.Date);
        return char.ToUpper(text[0], StudioFormat.Culture) + text[1..];
    }
}

public string EmptyMessage => OnlyOpenForBooking
    ? "На цей день немає занять, на які ще можна записатися."
    : "На цей день занять не заплановано.";

[RelayCommand]
private Task AppearingAsync() => LoadAsync(showSpinner: Sessions.Count == 0);
```

Чотири властивості зберігаються, дві обчислюються. `DayHeading` залежить від `SelectedDay`, тому над ним стоїть `NotifyPropertyChangedFor`. Текст порожнього дня залежить від фільтра: «занять немає» і «місць немає» це різні новини.

### Робимо: вибрати день

**Лістинг 5.37** — Вибір дня (`src/GymBooking.Presentation/ViewModels/Schedule/ScheduleViewModel.cs`)

```csharp
private Task SelectDayAsync(DayChipViewModel day)
{
    ArgumentNullException.ThrowIfNull(day);
    if (day == SelectedDay)
    {
        return Task.CompletedTask;
    }

    SelectedDay.IsSelected = false;
    day.IsSelected = true;
    SelectedDay = day;
    return LoadAsync(showSpinner: true);
}
```

Чотири присвоєння, жодного звернення до сторінки. Зняли позначку з попереднього дня, поставили на новий, запам'ятали, завантажили. Диск переїде сам: кожен день стрічки має власний `IsSelected`, а тригер у розмітці на нього дивиться (розділ 4.16).

![Рисунок 5.29 — Дотик до дня: хто що робить](figures/sched-seq.png){width=6.2in}

### Розмітка і ViewModel поруч

Ціль прив'язки — завжди *прив'язувана властивість* (`BindableProperty`), тобто властивість, яку MAUI вміє відстежувати. Джерело — будь-який об'єкт, але щоб інтерфейс реагував на зміни, джерело має реалізувати `INotifyPropertyChanged` (розділ 5.12). Без цього прив'язка прочитає значення один раз і більше не оновиться.

Режим прив'язки визначає напрямок синхронізації (таблиця 5.24). Більшість властивостей мають режим за замовчуванням `OneWay`. Властивості, що представляють введення людини, — `Entry.Text`, `DatePicker.Date`, `Picker.SelectedItem`, `Stepper.Value`, `Switch.IsToggled` — мають за замовчуванням `TwoWay`. Тому у формах GymBooking режим не вказано явно: `Text="{Binding SessionTitle}"` уже двобічна.


| Режим | Напрямок | Типове застосування | Приклад у GymBooking |
|:--------|:--------|:------------|:--------------|
| `OneWay` | Джерело → ціль | Показ даних | `Label.Text="{Binding DayHeading}"` |
| `TwoWay` | В обидва боки | Поля введення | `Entry.Text="{Binding Phone}"` |
| `OneTime` | Джерело → ціль, лише при встановленні контексту | Незмінні дані; заощаджує підписки | Не використовується: картки створюються заново при кожному завантаженні |
| `OneWayToSource` | Ціль → джерело | Рідко: значення, яке лише читає ViewModel | Не використовується |

Таблиця 5.24 — Режими прив'язки

Контекст змінюється на межі шаблону, і це найчастіше місце плутанини. Рисунок 5.30 показує, хто який об'єкт бачить.

![Рисунок 5.30 — Контекст прив'язки на сторінці розкладу](figures/g6-27.png){width=4.4in}

> **Як читати цю діаграму.** Діаграма об'єктів UML: прямокутник — конкретний елемент сторінки, ромб — «містить». Пунктирна стрілка йде проти дерева: дотик до картки має знайти команду сторінки.

Класична прив'язка знаходить властивість джерела за назвою через відображення (reflection) під час виконання. Це має дві вади. Перша — швидкодія: пошук через відображення повільніший за прямий виклик, що помітно в довгих списках. Друга — надійність: помилка в назві (`{Binding SesionTitle}`) не зупиняє збирання, а лише залишає поле порожнім і пише попередження в журнал, якого ніхто не читає.

*Компільовані прив'язки* усувають обидві вади. Якщо елемент або шаблон має атрибут `x:DataType`, компілятор XAML знає тип джерела і генерує прямий код доступу до властивості. Про помилку в назві компілятор повідомляє попередженням MAUIG2045 з іменем властивості й номером рядка. У GymBooking `x:DataType` вказано на кожній сторінці і в кожному шаблоні, а збірка Android у CI (розділ 5.16) виконує роль перевірки всіх прив'язок. Сучасні версії MAUI видають попередження для прив'язок, які не вдалося скомпілювати, тож відсутність `x:DataType` теж помітна.


Перевірити це можна на прикладі `code/cards`. Напишіть у ньому `Titel` замість `Title`:

```bash
dotnet build   # Step7_Card.xaml(12,25): warning MAUIG2045: Binding: Property "Titel" not found
```

Збирання попереджає, але не зупиняється. А якщо файл відтоді не мінявся, наступне збирання його не перечитує, і попередження зникає зі списку разом із нагадуванням про помилку. Щоб помилка справді була помилкою, додайте до файлу проєкту рядок:

```xml
<WarningsAsErrors>$(WarningsAsErrors);MAUIG2045</WarningsAsErrors>
```

> **Типова помилка. Прив'язка без x:DataType.**
>
> Назву `Titel` замість `Title` компілятор пропустить, на екрані буде порожнє місце, а попередження загубиться в журналі. На сторінці з двадцятьма прив'язками таку помилку шукають очима.
>
> *Як виправити.* `x:DataType` на сторінці й на кожному шаблоні. Тоді збирання назве рядок, а налаштування з попереднього абзацу перетворить попередження на помилку.

Найтонше місце компільованих прив'язок — прив'язка зсередини шаблону до властивості зовнішньої ViewModel. Кнопка «Візит» стоїть у шаблоні рядка відвідувача, тобто її контекст — `AttendeeItemViewModel`. Але команда `MarkAttendanceCommand` належить `SessionDetailsViewModel`, ViewModel усієї сторінки (лістинг 5.38).


**Лістинг 5.38** — Прив'язка з шаблону рядка до команди сторінки (`src/GymBooking.Maui/Views/Schedule/SessionDetailsPage.xaml`)

```xml
<HorizontalStackLayout Grid.Column="1" IsVisible="{Binding CanMarkVisit}">
    <Button Text="Візит" Style="{StaticResource TonalButton}"
            Command="{Binding MarkAttendanceCommand, Source={RelativeSource AncestorType={x:Type vm:SessionDetailsViewModel}}, x:DataType=vm:SessionDetailsViewModel}"
            CommandParameter="{Binding .}"
            SemanticProperties.Description="{Binding Name, StringFormat='Позначити візит: {0}'}" />
    <Button Text="Неявка" Style="{StaticResource RowButton}"
            Command="{Binding RecordNoShowCommand, Source={RelativeSource AncestorType={x:Type vm:SessionDetailsViewModel}}, x:DataType=vm:SessionDetailsViewModel}"
            CommandParameter="{Binding .}"
            SemanticProperties.Description="{Binding Name, StringFormat='Позначити неявку: {0}'}" />
</HorizontalStackLayout>
```

У прив'язці команди три частини. `Source={RelativeSource AncestorType=…}` каже: знайди серед предків елемента той, чий контекст має тип `SessionDetailsViewModel`, і візьми його як джерело. `x:DataType=vm:SessionDetailsViewModel` усередині самої прив'язки повідомляє компілятору тип цього джерела. Без цього атрибута компілятор шукав би `MarkAttendanceCommand` у типі шаблону, `AttendeeItemViewModel`, і повідомив би, що такої властивості немає. `CommandParameter="{Binding .}"` передає команді поточний рядок — того відвідувача, біля якого натиснуто кнопку. Так одна команда сторінки обслуговує всі рядки списку, а рядок не потребує посилання на свого «батька».

### Списки

Список занять змінюється інакше, ніж число: сама змінна лишається тією ж, інший лише вміст.

Список занять — теж властивість ViewModel, але зміна в списку не є зміною властивості: посилання на список те саме, змінився лише вміст. Для списків існує окремий інтерфейс `INotifyCollectionChanged`, і його реалізує `ObservableCollection<T>`. `CollectionView` підписується на події колекції і перемальовує лише додані чи видалені рядки.


![Рисунок 5.31 — Три способи оновити список на екрані](figures/g6-8.png){width=6in}

Різницю на рисунку 5.31 легко виміряти, порахувавши події:

**Лістинг 5.39** — Одна зміна проти чотирьох подій (`code/lab/Step2_Tests.cs`)

```csharp
public void Observable_collection_reports_one_changed_row()
{
    var rows = new ObservableCollection<string>(["Йога", "Пілатес", "Стретчинг"]);
    var events = new List<NotifyCollectionChangedAction>();
    rows.CollectionChanged += (_, e) => events.Add(e.Action);

    rows[1] = "Пілатес (повне)";

    events.ShouldBe([NotifyCollectionChangedAction.Replace]);   // перемалюють один рядок
}

[Fact]
public void Rebuilding_the_collection_redraws_everything()
{
    var rows = new ObservableCollection<string>(["Йога", "Пілатес", "Стретчинг"]);
    var events = new List<NotifyCollectionChangedAction>();
    rows.CollectionChanged += (_, e) => events.Add(e.Action);

    rows.Clear();
    foreach (var row in new[] { "Йога", "Пілатес (повне)", "Стретчинг" })
    {
        rows.Add(row);
    }

    events.Count.ShouldBe(4);                                    // очищення і три вставки
```

GymBooking використовує обидва підходи свідомо (таблиця 5.25).


| Підхід | Де в GymBooking | Переваги | Недоліки |
|:----------|:----------|:----------|:----------|
| Замінити весь список: `Sessions = newList`, тип `IReadOnlyList<T>` | Розклад, записані, лист очікування, клієнти, абонементи | Простий і передбачуваний код; список ніколи не буває «наполовину оновленим»; легко тестувати | Перемальовується весь список; позиція прокрутки може скинутися |
| Змінювати колекцію на місці: `ObservableCollection<T>` | Стрічка днів у розкладі | Анімації вставки й видалення, збереження прокрутки | Зміни мають відбуватися в потоці інтерфейсу; легко отримати змішаний стан після помилки |

Таблиця 5.25 — Два способи оновлювати список на екрані

Список занять на день рідко перевищує десяток рядків і щоразу приходить із бази цілим. Заміна списку тут дешевша за будь-яке порівняння старого й нового вмісту. Стрічка днів, навпаки, створюється один раз, а змінюється лише виділення в ній, тому кожен день має власну властивість `IsSelected`.


> **Типова помилка. Очистити й заповнити колекцію, коли змінився один рядок.**
>
> Код `rows.Clear()` і цикл із `Add` виглядає невинно. Екран отримує чотири події замість однієї, список мерехтить, прокрутка стрибає на початок, а читач екрана починає читати спочатку.
>
> *Як виправити.* Якщо відомо, що змінилося, замініть один елемент. Якщо відомий лише новий список цілком, замініть усю властивість: одна подія, і старий вміст видно до останньої миті.

## 5.13 ViewModel заняття

Розклад оживає, але все ще лише показує. На екрані заняття людина *діє*: записує, скасовує, відмічає візит. Дій багато, а писати кожну руками довго.

### Код, який пише компілятор

> **Нагадування, розділ 5.5.** *Генератор вихідного коду* (source generator) — компонент компілятора Roslyn, який під час компіляції аналізує код проєкту і додає до нього нові файли C#. Згенерований код компілюється разом із рукописним, видимий у налагоджувачі і не використовує відображення (reflection) під час виконання.

Остання властивість важлива для мобільного застосунку. Код, що спирається на відображення, повільніше запускається і погано переносить обрізання збірок (trimming), яке зменшує розмір пакета Android. Згенерований код позбавлений цих проблем, бо після компіляції нічим не відрізняється від написаного вручну. Згенеровані файли можна побачити, якщо зібрати проєкт із властивостями `EmitCompilerGeneratedFiles=true` і `CompilerGeneratedFilesOutputPath`=тека. Для Presentation генератори створюють понад 3800 рядків.


Для MVVM такий генератор дає бібліотека CommunityToolkit.Mvvm [8]. Ось та сама картка:

**Лістинг 5.40** — Картка з генератором коду (`code/lab/Step2_CardGenerated.cs`)

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GymBooking.Screens.Lab.Step2;

/// <summary>Те саме, що CardByHand, але службовий код дописує генератор.</summary>
public sealed partial class CardGenerated : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FreeText))]
    [NotifyCanExecuteChangedFor(nameof(BookCommand))]
    public partial int Free { get; set; } = 1;

    public string FreeText => $"Вільно: {Free}";

    [RelayCommand(CanExecute = nameof(HasFreePlace))]
    private void Book() => Free--;

    private bool HasFreePlace() => Free > 0;
}
```

Атрибути читаються майже як речення. `[ObservableProperty]`: ця властивість повідомляє про зміни. `[NotifyPropertyChangedFor(nameof(FreeText))]`: разом із нею змінюється напис. `[NotifyCanExecuteChangedFor(nameof(BookCommand))]`: і кнопку треба перепитати, чи вона ще доступна. Слово `partial` біля властивості й класу є домовленістю з генератором: ми оголосили, він реалізує. Рисунок 5.32 показує, хто що написав.

![Рисунок 5.32 — Що пишемо ми і що дописує генератор](figures/g6-6.png){width=5.4in}

> **Як читати цю діаграму.** Обидва нижні прямокутники — один клас, розділений на два файли; для програми межі між ними немає. Трикутник читається «успадковує».

### Подивитися на створене

Довіряти генератору легше, коли його код видно. У `lab` увімкнено `EmitCompilerGeneratedFiles`, тож після збирання створені файли лежать у `obj/Debug/net11.0/generated`. Ось властивість фільтра «лише з вільними місцями» з екрана розкладу (повні імена типів скорочено):

**Лістинг 5.41** — Код, який генератор створив для однієї властивості (`generated/OnlyOpenForBooking.g.cs`)

```csharp
public partial bool OnlyOpenForBooking
{
    get => field;
    set
    {
        if (!EqualityComparer<bool>.Default.Equals(field, value))
        {
            OnOnlyOpenForBookingChanging(value);
            OnOnlyOpenForBookingChanging(default, value);
            OnPropertyChanging(__KnownINotifyPropertyChangingArgs.OnlyOpenForBooking);
            OnPropertyChanging(__KnownINotifyPropertyChangingArgs.EmptyMessage);
            field = value;
            OnOnlyOpenForBookingChanged(value);
            OnOnlyOpenForBookingChanged(default, value);
            OnPropertyChanged(__KnownINotifyPropertyChangedArgs.OnlyOpenForBooking);
            OnPropertyChanged(__KnownINotifyPropertyChangedArgs.EmptyMessage);
        }
    }
}

partial void OnOnlyOpenForBookingChanging(bool value);
partial void OnOnlyOpenForBookingChanged(bool value);
```

Шукати файл на диску не обов'язково. У Solution Explorer розкрийте в проєкті *Dependencies → Analyzers → CommunityToolkit.Mvvm.SourceGenerators → …ObservablePropertyGenerator* і відкрийте файл із назвою своєї ViewModel.

![Рисунок 5.33 — Згенерований код у Visual Studio](figures/ide-generated.png){width=6.2in}

У згенерованому коді видно всі три правила лістингу 5.35: порівняння перед присвоєнням, правильне ім'я властивості і сповіщення про залежну властивість. Є й три деталі, яких у ручному варіанті не було.

1.  Ключове слово `field` (C# 14) звертається до прихованого поля, яке компілятор створює для властивості. Окреме поле `_onlyOpenForBooking` більше не потрібне.

2.  Об'єкти `PropertyChangedEventArgs` створено один раз і закешовано у класі `__KnownINotifyPropertyChangedArgs`. Ручний варіант виділяв новий об'єкт при кожній зміні.

3.  Частинні методи `On…Changing` і `On…Changed` — точки розширення. Якщо їх не реалізувати, компілятор прибере виклики повністю. GymBooking реалізує їх у трьох місцях: очищення помилки поля (лістинг 5.76), обмеження місткості після вибору залу (`OnSelectedHallChanged`) і запуск пошуку з затримкою (`OnSearchTextChanged`, розділ 5.16).

Раніше бібліотека пропонувала інший синтаксис: атрибут на приватному полі, з якого генератор робив публічну властивість. Частинні властивості з'явилися в C# 13, і з версії 8.4 бібліотека рекомендує саме їх [8]. GymBooking використовує лише новий синтаксис, щоб у проєкті не змішувалися два стилі.

Таблиця 5.26 зводить атрибути бібліотеки, які використано в коді лекції.


| Атрибут або метод | Що генерує | Приклад у GymBooking |
|:------------|:------------|:------------|
| `[ObservableProperty]` на частинній властивості | Реалізацію зі сповіщенням і точками розширення | `Name`, `Sessions`, `State` — 55 властивостей |
| `[NotifyPropertyChangedFor(nameof(X))]` | Додаткове сповіщення про залежну властивість X | `State` → `IsLoading`, `IsContent`, `IsEmpty`, `IsError` |
| `partial void OnXChanged(T value)` | Нічого; це реалізація точки розширення | Очищення `PhoneError` після редагування телефону |
| `[RelayCommand]` на методі | Властивість-команду XCommand | `SaveCommand`, `RefreshCommand` — 39 команд |
| `[RelayCommand(AllowConcurrentExecutions = true)]` | Команду, яку можна запускати, поки попередній запуск триває | `SelectDayCommand`, `ToggleOnlyOpenCommand` |
| Базовий клас `ObservableObject` | Нічого; реалізує `INotifyPropertyChanged` і `INotifyPropertyChanging` | `ViewModelBase`, `DayChipViewModel` |

Таблиця 5.26 — Атрибути `CommunityToolkit.Mvvm` у GymBooking

### Команди

Атрибут `[RelayCommand]` перетворює метод на команду. Ім'я команди утворюється з імені методу: суфікс Async відкидається, додається `Command`. Для методу `SelectDayAsync(DayChipViewModel day)` генератор створює код лістингу 5.42.


**Лістинг 5.42** — Згенерована команда вибору дня (`generated/SelectDayCommand.g.cs`)

```csharp
private AsyncRelayCommand<DayChipViewModel>? selectDayCommand;

public IAsyncRelayCommand<DayChipViewModel> SelectDayCommand =>
    selectDayCommand ??= new AsyncRelayCommand<DayChipViewModel>(
        new Func<DayChipViewModel, Task>(SelectDayAsync),
        AsyncRelayCommandOptions.AllowConcurrentExecutions);
```

Команда створюється ліниво при першому зверненні і далі живе стільки, скільки ViewModel. Тип залежить від сигнатури методу: синхронний метод дає `RelayCommand`, метод, що повертає `Task`, — `AsyncRelayCommand`, метод із параметром — узагальнену версію з типом параметра.

> **Визначення 5.23. Асинхронна команда** (`AsyncRelayCommand`) — реалізація `ICommand`, яка виконує асинхронний метод, зберігає завдання поточного виконання у властивості `ExecutionTask`, повідомляє про виконання через `IsRunning` і за замовчуванням повертає `false` з `CanExecute`, поки попереднє виконання не завершилося.


Рисунок 5.34 зводить поведінку команди до двох станів.

![Рисунок 5.34 — Два стани асинхронної команди](figures/g6-7.png){width=5.4in}

> **Як читати цю діаграму.** Діаграма станів UML: прямокутник — стан, стрілка — перехід, напис «подія / наслідок» на стрілці каже, що спричинило перехід і що при цьому сталося.

Остання частина визначення — вбудований захист від подвійного натискання. Поки триває збереження, кнопка «Зареєструвати» вимкнена, бо команда сама повідомляє рушію прив'язок, що зараз її виконати не можна. GymBooking має і другий рівень захисту, прапорець `IsBusy` у базовому класі (розділ 5.14), бо одна дія може запускатися з кількох місць: кнопкою і клавішею «Готово» на клавіатурі телефону.

Для стрічки днів захист від повторного запуску шкодить. Людина швидко гортає дні, і якщо команда `SelectDayCommand` вимикається на час завантаження, торкання інших днів губляться. Тому для цієї команди дозволено паралельні виконання, а змішування відповідей від різних днів відкидає лічильник версій (розділ 5.16).

Асинхронна команда має ще одну перевагу, важливу для тестів. Метод `ExecuteAsync` повертає `Task`, тож тест може дочекатися завершення команди і лише тоді перевіряти стан ViewModel. Із синхронним `Execute` тест мусив би вгадувати, скільки чекати.

Необроблений виняток усередині асинхронної команди не зникає безслідно. Бібліотека за замовчуванням повторно викидає його в контексті синхронізації, тобто в потоці інтерфейсу, і застосунок аварійно завершується [8]. Це правильна поведінка за замовчуванням: помилку видно одразу. Але людина за стійкою адміністратора не повинна бачити, як застосунок зникає з екрана, тому базовий клас перехоплює винятки сценаріїв сам і перетворює їх на зрозумілі повідомлення.


> **Поясніть своїми словами.** Команда вимикає кнопку, поки працює. Чому для вибору дня в розкладі цей захист довелося зняти, хоча для «Зареєструвати» він потрібен?

### Робимо: ViewModel заняття

У застосунку той самий прийом виглядає так. Початок ViewModel картки заняття:

**Лістинг 5.43** — SessionDetailsViewModel: стан екрана заняття (`src/GymBooking.Presentation/ViewModels/Schedule/SessionDetailsViewModel.cs`)

```csharp
public sealed partial class SessionDetailsViewModel(
    ISender sender,
    INavigator navigator,
    TimeProvider time,
    IDialogService dialogs,
    IErrorReporter errors) : ViewModelBase(dialogs, errors), INavigationTarget, IPageLifecycle
{
    public const int MaxReasonLength = 200;

    private Guid _sessionId;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanBook), nameof(CanCancelSession))]
    public partial SessionCardViewModel? Summary { get; set; }

    [ObservableProperty]
    public partial string? CancellationReason { get; set; }

    /// <summary>Скасування запису зараз буде пізнім і спише візит (BR-04, UC-04 3а).</summary>
    [ObservableProperty]
    public partial bool CancellationWouldBeLate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BookingsHeader))]
    public partial IReadOnlyList<AttendeeItemViewModel> Bookings { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWaitlist), nameof(WaitlistHeader))]
    public partial IReadOnlyList<WaitlistItemViewModel> Waitlist { get; set; } = [];

    [ObservableProperty]
    public partial string DayText { get; set; } = string.Empty;

    public bool CanBook => _status == SessionStatus.Scheduled;

    public bool CanCancelSession => _status == SessionStatus.Scheduled;

    public bool HasWaitlist => Waitlist.Count > 0;

    public string BookingsHeader => $"Записані ({Bookings.Count(b => b.Status == AttendeeStatus.Booked)})";

    public string WaitlistHeader => $"Лист очікування ({Waitlist.Count})";
```

Прочитайте атрибути: зміна `Bookings` тягне за собою заголовок «Записані (4)», зміна `Waitlist` — заголовок черги й саму її видимість. Прапорців «показати список» немає, усе обчислюється з даних.

**Що маєте побачити.** Приберіть `[NotifyPropertyChangedFor(nameof(FreeText))]` у `CardGenerated`. Два тести стануть червоними, і обидва скажуть те саме: про напис забули.

**Підсумок.** Однаковий код пише компілятор, ми пишемо лише те, що відрізняє властивість: її ім'я, тип і те, що від неї залежить. Тепер стан екрана можна додавати дешево. Час спитати, скільки станів у нього взагалі є.

### Робимо: записати й скасувати

Адміністраторка бачить «Пілатес» і торкається «Записати клієнта». ViewModel заняття не записує сама: спершу треба вибрати, кого. Вона відкриває сторінку вибору й передає ідентифікатор заняття. Запис виконає вже та сторінка, а заняття перечитає дані, коли знову з'явиться.

А от скасування відбувається тут.

**Лістинг 5.44** — Скасувати запис: запитати, виконати, перечитати (`src/GymBooking.Presentation/ViewModels/Schedule/SessionDetailsViewModel.cs`)

```csharp
private async Task CancelBookingAsync(AttendeeItemViewModel attendee)
{
    ArgumentNullException.ThrowIfNull(attendee);
    var message = CancellationWouldBeLate
        ? $"Скасування буде пізнім: з абонемента клієнта {attendee.Name} спишеться візит."
        : "Місце звільниться, і його автоматично отримає перший у листі очікування.";
    if (!await Dialogs.ConfirmAsync("Скасувати запис?", message, "Скасувати запис", "Залишити"))
    {
        return;
    }

    await RunAndReloadAsync(
        () => sender.SendAsync(new CancelBooking(_sessionId, attendee.MemberId)),
        $"Запис клієнта {attendee.Name} скасовано");
}
```

Прочитаймо метод як розмову. *Що буде, якщо скасувати?* Відповідь залежить від `CancellationWouldBeLate`, і цю відповідь дав сценарій, а не екран. *Ви певні?* Порт діалогів повертає `true` або `false`. *Виконую.* Команда `CancelBooking` іде до ядра. *Готово.* Коротке повідомлення і свіжі дані.

**Лістинг 5.45** — Спільний кінець усіх дій екрана (`src/GymBooking.Presentation/ViewModels/Schedule/SessionDetailsViewModel.cs`)

```csharp
private async Task RunAndReloadAsync(Func<Task<Result>> action, string successMessage)
{
    if (await ExecuteAsync(action))
    {
        await Dialogs.ToastAsync(successMessage);
        await LoadAsync(showSpinner: false);
    }
}
```

![Рисунок 5.35 — Скасування запису від дотику до оновленого екрана](figures/cancel-seq.png){width=6.3in}

Чому після вдалої дії екран перечитує *все*, а не прибирає один рядок? Бо скасування могло змінити більше, ніж видно: перший із черги отримав місце. Екран не знає цього правила й не повинен. Він питає ще раз.

## 5.14 Базова ViewModel і стани

Адміністраторка відкрила розклад і бачить порожнє місце. Занять немає? Ще вантажиться? Щось зламалося? Порожній екран однаковий для всіх трьох відповідей.

### Три прапорці

Перше, що спадає на думку, — додати прапорці:

**Лістинг 5.46** — Стан екрана трьома прапорцями (`code/lab/Step3_ThreeFlags.cs`)

```csharp
namespace GymBooking.Screens.Lab.Step3;

/// <summary>Стан екрана трьома прапорцями: кожен метод мусить пам'ятати про всі три.</summary>
public sealed class ThreeFlags
{
    public bool IsLoading { get; private set; }

    public bool IsEmpty { get; private set; }

    public bool HasError { get; private set; }

    public void Start() => IsLoading = true;               // забули зняти HasError

    public void Failed()
    {
        IsLoading = false;
        HasError = true;
    }

    public void Loaded(int count)
    {
        IsLoading = false;
        IsEmpty = count == 0;                              // і тут забули
    }
}
```

Тест проходить звичайним шляхом адміністратора: помилка, повтор, порожній день.

**Лістинг 5.47** — Прапорці розходяться з дійсністю (`code/lab/Step3_Tests.cs`)

```csharp
public void Three_flags_drift_into_an_impossible_picture()
{
    var page = new ThreeFlags();
    page.Start();
    page.Failed();

    page.Start();                          // людина натиснула «Спробувати ще раз»
    (page.IsLoading && page.HasError).ShouldBeTrue();

    page.Loaded(count: 0);
    (page.IsEmpty && page.HasError).ShouldBeTrue();
}
```

Після повтору екран показує індикатор поверх повідомлення про помилку, а потім «занять немає» разом із «не вдалося завантажити». Причина не в неуважності. Три незалежні прапорці дають вісім комбінацій, а справжніх станів чотири; решту забороняє лише пам'ять програміста, рисунок 5.36.

![Рисунок 5.36 — Вісім комбінацій проти чотирьох станів](figures/g6-9.png){width=5.8in}

У лекції 1 ми вже робили таке з моделлю: неможливий стан має бути неможливо записати. Екран заслуговує на те саме.

> **Нагадування, розділ 5.7.** *Стан екрана* (page state) — одне з чотирьох взаємовиключних значень, яке описує, що показує екран у кожен момент: `Loading` (дані завантажуються), `Content` (є що показати), `Empty` (завантаження вдалося, але показувати нічого) і `Error` (завантаження не вдалося). Переходи між станами утворюють скінченний автомат (рисунок 5.37).


**Лістинг 5.48** — Той самий екран з одним станом (`code/lab/Step3_OneState.cs`)

```csharp
namespace GymBooking.Screens.Lab.Step3;

public enum PageState { Loading, Content, Empty, Error }

/// <summary>Стан екрана одним значенням: попереднє зникає саме.</summary>
public sealed class OneState
{
    public PageState State { get; private set; } = PageState.Loading;

    public void Start() => State = PageState.Loading;

    public void Failed() => State = PageState.Error;

    public void Loaded(int count) => State = count == 0 ? PageState.Empty : PageState.Content;

    public string Shows() => State switch
    {
        PageState.Loading => "індикатор",
        PageState.Content => "список",
        PageState.Empty => "пояснення і кнопка дії",
        PageState.Error => "причина і кнопка повтору",
        _ => throw new InvalidOperationException($"Невідомий стан: {State}."),
    };
}
```

![Рисунок 5.37 — Стани екрана та переходи між ними](figures/g6-10.png){width=5.4in}

Слово *взаємовиключні* в означенні робить усю роботу: одне значення переліку не може бути водночас «вантажу» і «помилка», тож комбінацію, яку ми щойно бачили в тесті, тепер неможливо навіть записати. Прапорці `IsLoading`, `IsContent`, `IsEmpty`, `IsError` у застосунку все ж існують, але лише як похідні властивості для зручних прив'язок у XAML, і всі вони обчислюються з `State`.

Таблиця 5.27 описує, що бачить людина в кожному стані і що може зробити.


| Стан | Що на екрані | Що може зробити людина | Приклад тексту |
|:------|:------------|:----------|:--------------|
| `Loading` | Індикатор і короткий текст про те, що відбувається | Чекати; навігація назад доступна | «Завантажуємо розклад…» |
| `Content` | Список, картка або форма | Усе, що передбачає екран | — |
| `Empty` | Пояснення, чому порожньо, і, де можна, кнопка дії  | Виконати дію, яка створить дані  | «На цей день занять не заплановано.» + «Запланувати заняття» |
| `Error` | Що сталося і що можна спробувати | Повторити завантаження | «Не вдалося завантажити дані. Перевірте, чи є вільне місце на пристрої, і спробуйте ще раз.» |

Таблиця 5.27 — Стани екрана в GymBooking

Порожній стан у GymBooking завжди пояснює *причину* і, якщо це можливо, пропонує *дію*. Розклад, відфільтрований за вільними місцями, пише інше пояснення, ніж розклад без фільтра, бо причини порожнечі різні: в одному випадку занять немає взагалі, в іншому всі заняття заповнені. Форма «Нове заняття» переходить у стан `Empty`, коли в студії немає жодного активного тренера чи залу, і пояснює, чого бракує, замість того щоб показати форму з порожніми списками.


Рисунок 5.38 показує, як ці стани виглядають на екрані розкладу. Четвертий, `Content`, — це звичайний список.

![Рисунок 5.38 — Схема екрана: завантаження, порожній день і помилка](figures/g6-11.png){width=6.2in}

> **Поясніть своїми словами.** Чому стан `Empty` окремий, а не просто `Content` із порожнім списком? Що втратила б людина, якби ми їх об'єднали?

### Базова ViewModel

Кожен екран застосунку проходить ті самі стани, тож логіка переходів живе в одному місці.

Лістинг 5.49 — метод базового класу, через який завантажують дані екрани застосунку.


**Лістинг 5.49** — Завантаження екрана з переходами між станами (`src/GymBooking.Presentation/ViewModels/ViewModelBase.cs`)

```csharp
protected async Task LoadPageAsync(Func<Task<Result>> load, bool showSpinner = true)
{
    ArgumentNullException.ThrowIfNull(load);
    if (showSpinner)
    {
        State = PageState.Loading;
    }

    try
    {
        var result = await load();
        if (result.IsFailure)
        {
            ErrorMessage = result.Error.Message;
            State = PageState.Error;
        }
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        Errors.Report(ex, $"{GetType().Name}.Load");
        ErrorMessage = "Не вдалося завантажити дані. Перевірте, чи є вільне місце на пристрої, і спробуйте ще раз.";
        State = PageState.Error;
    }
}
```

Метод не встановлює стан `Content` сам, бо лише конкретна ViewModel знає, що вважати порожнім результатом: для розкладу це порожній список занять, для форми нового заняття — відсутність тренерів або залів. Делегат `load` завершує роботу встановленням `Content` або `Empty` (лістинг 5.50), а базовий клас відповідає за все, що може піти не так.


**Лістинг 5.50** — Завантаження розкладу (`src/GymBooking.Presentation/ViewModels/Schedule/ScheduleViewModel.cs`)

```csharp
private Task LoadAsync(bool showSpinner)
{
    var version = ++_loadVersion;
    var day = SelectedDay.Date;
    var onlyOpen = OnlyOpenForBooking;
    return LoadPageAsync(async () =>
    {
        var result = await _sender.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(
            new GetSchedule(day, day, onlyOpen));
        if (version != _loadVersion)
        {
            return Result.Success();
        }

        if (result.IsSuccess)
        {
            Sessions = result.Value.Select(s => new SessionCardViewModel(s, _time)).ToList();
            State = Sessions.Count == 0 ? PageState.Empty : PageState.Content;
        }

        return result;
    }, showSpinner);
}
```

Рядки з `_loadVersion` поки пропустіть, їм присвячено розділ 5.16.

Параметр `showSpinner` розрізняє перше завантаження і оновлення. Коли людина тягне список донизу, щоб оновити його, `RefreshView` уже показує власний індикатор, і перемикання на стан `Loading` прибрало б список з-під пальця. Тому оновлення викликає `LoadAsync(showSpinner: false)`, і список лишається на місці, доки не прийдуть нові дані. Той самий параметр використовує команда `AppearingCommand`: при поверненні на розклад з картки заняття індикатор з'являється лише тоді, коли список ще порожній.

### Дія, яка змінює дані

Завантаження і дії користувача обробляють помилки по-різному, і це свідоме рішення. Якщо не завантажився розклад, екрану нема чого показати, і помилка займає його місце. Якщо не вдалося записати клієнта, розклад лишається правильним, а людині треба лише пояснити, чому дію не виконано. Лістинг 5.51 — метод для дій.


**Лістинг 5.51** — Виконання дії користувача (`src/GymBooking.Presentation/ViewModels/ViewModelBase.cs`)

```csharp
protected async Task<bool> ExecuteAsync(Func<Task<Result>> action, Func<Error, Task>? onFailure = null)
{
    ArgumentNullException.ThrowIfNull(action);
    if (IsBusy)
    {
        return false;
    }

    IsBusy = true;
    try
    {
        var result = await action();
        if (result.IsSuccess)
        {
            return true;
        }

        await (onFailure?.Invoke(result.Error) ?? Dialogs.AlertAsync("Не вдалося", result.Error.Message));
        return false;
    }
    catch (ConcurrencyConflictException ex)
    {
        await Dialogs.AlertAsync("Дані щойно змінилися", ex.Message);
        await ReloadAfterConflictAsync();
        return false;
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        Errors.Report(ex, $"{GetType().Name}.Execute");
        await Dialogs.AlertAsync("Щось пішло не так", UnexpectedErrorMessage);
        return false;
    }
    finally
    {
        IsBusy = false;
    }
}
```

![Рисунок 5.39 — Чим може закінчитися дія на екрані](figures/g6-12.png){width=5.6in}

> **Як читати цю діаграму.** Діаграма діяльності UML: дії по порядку, ромби — розгалуження. Зверніть увагу, що всі чотири гілки сходяться перед останньою дією. Це блок `finally`: екран розблокується за будь-якого кінця.

Чотири гілки рисунка 5.39 відповідають коду.

1.  Дія вже виконується. Повторний виклик ігнорується, а кнопки, прив'язані до `IsNotBusy`, вимкнені.

2.  Сценарій повернув бізнес-помилку. Форма може передати власний обробник, щоб показати помилку поруч із полем (розділ 5.17). Без обробника помилка з'являється в діалозі з текстом, який сформулював домен.

3.  Конфлікт конкурентності з лекції 2: хтось змінив те саме заняття з іншого пристрою або з іншого екрана. Людині пояснюють, що сталося, а екран перечитує дані через віртуальний метод `ReloadAfterConflictAsync`. Картка заняття перевизначає його, бо після конфлікту список записаних на ній уже застарів.

4.  Будь-який інший виняток — технічна помилка, якої людина не може виправити. Її подробиці потрапляють у журнал через порт `IErrorReporter`, а людина бачить загальне повідомлення без стеку викликів і назв класів.

Метод повертає `bool`, а не `Result`, бо про невдачу людині вже повідомлено. Викликові лишається вирішити, що робити після успіху: показати коротке повідомлення, перечитати картку, повернутися назад.

### Що ще живе в базовому класі

Таблиця 5.28 перелічує члени `ViewModelBase`. Список навмисно короткий: базовий клас, у який складають усе спільне, швидко перетворюється на «божественний об'єкт», від якого залежать усі екрани.


| Член | Тип | Призначення |
|:----------|:--------|:----------------|
| `Title` | властивість | Заголовок сторінки в навігаційній панелі |
| `IsBusy`, `IsNotBusy` | властивості | Чи виконується дія; для вимкнення кнопок |
| `State` і похідні `IsLoading`, `IsContent`, `IsEmpty`, `IsError` | властивості | Стан екрана (розділ 5.7) |
| `ErrorMessage` | властивість | Текст для стану `Error` |
| Dialogs, Errors | захищені властивості | Порти діалогів і звіту про помилки |
| `LoadPageAsync` | захищений метод | Завантаження з переходами між станами |
| `ExecuteAsync` | захищений метод | Дія користувача з обробкою помилок і конфліктів |
| `ReloadAfterConflictAsync` | віртуальний метод | Що робити після конфлікту конкурентності |

Таблиця 5.28 — Члени `ViewModelBase`

Усе інше, наприклад пошук із затримкою, живе в окремих проміжних класах. `MemberSearchViewModel` — абстрактний предок двох екранів, які шукають клієнтів: списку клієнтів і вибору клієнта для запису. Відмінність між ними лише в тому, що відбувається після дотику до рядка.

### Панель станів

ViewModel знає, у якому стані екран, але не знає, як цей стан виглядає. Вигляд один на весь застосунок, тож йому потрібне власне місце.

ViewModel проводить екран через автомат на рисунку 5.37. Компонент `StatePanel` закриває цей розрив: він отримує значення `State` і показує для кожного з трьох «нестандартних» станів однакову на всіх екранах картину (таблиця 5.29). У стані `Content` панель приховується, і видно звичайний вміст сторінки.


| Стан | Що видно | Дія | Для читача екрана |
|:------|:------------|:----------|:------------|
| `Loading` | Індикатор активності і текст «Завантажуємо розклад…» | Немає | Текст читається, коли до нього доходить фокус |
| `Empty` | Нейтральне коло зі знаком «○» і пояснення, чому порожньо | Кнопка наступного кроку, якщо сторінка її передала («Запланувати заняття») | Коло приховане; читається пояснення і кнопка |
| `Error` | Червоне коло зі знаком «!» і зрозумілий опис причини | «Спробувати ще раз» | Повідомлення озвучується одразу, без дії людини |
| `Content` | Панель прихована | — | — |

Таблиця 5.29 — Що показує `StatePanel` у кожному стані

Порожній стан заслуговує на окрему увагу. Пустий екран без пояснення людина сприймає як збій: «нічого не завантажилося». Тому `StatePanel` у стані `Empty` завжди показує текст, який пояснює причину, а сторінка може додати кнопку наступного кроку. На розкладі текст залежить від фільтра («На цей день занять не заплановано.» або «На цей день немає занять, на які ще можна записатися.»), а кнопка «Запланувати заняття» веде на форму нового заняття. Порожній список перетворюється з тупика на початок роботи.


**Лістинг 5.52** — StatePanel: вигляд для кожного стану (`src/GymBooking.Maui/Controls/StatePanel.cs`)

```csharp
private void Update()
{
    var state = State;
    IsVisible = state != PageState.Content;
    _spinner.IsVisible = _spinner.IsRunning = state == PageState.Loading;
    _badge.IsVisible = state is PageState.Empty or PageState.Error;

    switch (state)
    {
        case PageState.Loading:
            _message.Text = LoadingText;
            _action.IsVisible = false;
            break;

        case PageState.Empty:
            _badgeText.Text = "○";
            Theme.SetColor(_badge, BackgroundColorProperty, "SurfaceVariant");
            Theme.SetColor(_badgeText, Label.TextColorProperty, "OnSurfaceVariant");
            _message.Text = EmptyText;
            ShowAction(EmptyActionText, EmptyActionCommand);
            break;

        case PageState.Error:
            _badgeText.Text = "!";
            Theme.SetColor(_badge, BackgroundColorProperty, "DangerContainer");
            Theme.SetColor(_badgeText, Label.TextColorProperty, "OnDangerContainer");
            _message.Text = ErrorText;
            ShowAction("Спробувати ще раз", RetryCommand);
            if (!string.IsNullOrEmpty(ErrorText))
            {
                // Помилка з'являється без дії людини, тож читач екрана має її озвучити сам.
                SemanticScreenReader.Announce(ErrorText);
            }

            break;
    }
}

private void ShowAction(string text, ICommand? command)
```

Виклик `SemanticScreenReader.Announce` пояснюється різницею між зміною, яку людина спричинила, і зміною, яка сталася сама. Коли людина натискає кнопку, фокус читача екрана вже біля неї, і результат дії природно читається далі. Помилка завантаження приходить сама, поки фокус може бути будь-де, тож без явного оголошення незряча людина не дізналася б, що екран не завантажився.

На сторінці `StatePanel` займає ту саму клітинку сітки, що й список, і стоїть після нього в розмітці. Пізніший елемент малюється поверх, тож панель із фоном Background закриває порожній чи застарілий список. Плаваюча кнопка «+» оголошена ще пізніше і залишається доступною в будь-якому стані.

### Чотири стани наживо

![Рисунок 5.40 — Розклад із заняттями, порожній день і темна тема](figures/gym-states.png){width=6.3in}

Порожній день на рисунку 5.40 не схожий на поломку: він пояснює себе й пропонує наступний крок.

### Екран запуску

Є екран, який теж вантажить і теж може не завантажити: перший.

Після лекції 2 застосунок має перед першим запитом підготувати базу: застосувати міграції й доставити події, які лишилися в outbox. Найочевидніше місце для цього — метод `App.OnStart`. Але він виконується до появи першого екрана. Якщо міграція займає секунду, людина бачить застиглу заставку; якщо міграція завершується помилкою, про неї знає лише журнал, а людина дивиться на застосунок без даних.

Тому підготовку виділено в окремий крок за інтерфейсом `IAppInitializer`, а викликає його окремий екран, `StartupPage`. Він показує, що відбувається, а в разі невдачі пояснює її й пропонує повторити. Реалізація для MAUI застосовує міграції в окремій області залежностей і, у навчальній збірці, додає демонстраційні дані, якщо база порожня.


Екран запуску має рівно два кінці, і рисунок 5.41 показує обидва.

![Рисунок 5.41 — Екран запуску: два можливі кінці](figures/g6-13.png){width=5.2in}

Стан тут міняє вже знайомий метод із `try` і `catch`:

**Лістинг 5.53** — Підготовка застосунку: успіх веде до розкладу, помилка лишає пояснення (`src/GymBooking.Presentation/ViewModels/Startup/StartupViewModel.cs`)

```csharp
private async Task InitializeAsync()
{
    State = PageState.Loading;
    try
    {
        await initializer.InitializeAsync();
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        Errors.Report(ex, "Startup");
        ErrorMessage = "Не вдалося підготувати базу даних. Перевірте, чи є вільне місце на пристрої, і спробуйте ще раз.";
        State = PageState.Error;
        return;
    }

    State = PageState.Content;
    await navigator.GoToAsync(account.NeedsSignIn ? Routes.SignIn : Routes.Schedule);
}
```

Умова `NeedsSignIn` поки що завжди хибна: вхід потрібен лише застосункові із сервером (лекція 6).

Перехід на розклад стоїть останнім рядком, після `try`. Іншого шляху до розкладу немає, тож людина не може опинитися на екрані, для якого ще немає бази.

У лекції 2 ми бачили ще один, третій кінець: застосунок закрили посеред міграції, рядок замка лишився в базі, і наступний запуск чекає, доки його хтось відімкне. Для людини це виглядає як «Готуємо розклад студії…» без кінця, тобто як стан `Loading`, з якого немає виходу. Лістинг 5.53 від цього не захищений: він перехоплює винятки, а нескінченне чекання винятку не дає. Захист складається з двох частин: обмеження часу в самій підготовці (токен, який скасується через кілька секунд) і стан `Error` з поясненням «Попереднє оновлення не завершилося» замість індикатора. Вправа 4 просить це зробити.

**Лістинг 5.54** — Корінь композиції застосунку (`src/GymBooking.Maui/MauiProgram.cs`)

```csharp
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>().UseFlatInputs().ConfigureFonts(fonts =>
        {
            // Псевдоніми, на які посилаються стилі. Ліцензія шрифтів: docs/SofiaSans-OFL.txt.
            fonts.AddFont("SofiaSans-Regular.ttf", "SofiaSans");
            fonts.AddFont("SofiaSans-Bold.ttf", "SofiaSansBold");
            fonts.AddFont("SofiaSansExtraCondensed-ExtraBold.ttf", "SofiaSansScore");
        });

        // Файл бази лежить у закритій теці застосунку (лекція 2, розділ 2.14).
        var databasePath = Path.Combine(FileSystem.AppDataDirectory, "gymbooking.db3");

        // Журнал на пристрої (лекція 7, розділ 7.8). У навчальній збірці пишемо й інформаційні записи,
        // у релізній лише попередження і помилки. Повідомлення EF Core нижче попереджень не потрібні ніде:
        // це текст SQL-команд, і він заповнив би журнал за хвилину.
        var fileLog = new FileLog(new FileLogOptions(Path.Combine(FileSystem.AppDataDirectory, "logs"))
        {
            MinimumLevel = BuildFlags.Debug ? LogLevel.Information : LogLevel.Warning,
        });
        builder.Logging.AddProvider(fileLog);
        builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
#if DEBUG
        builder.Logging.AddDebug();
#endif

        builder.Services
            .AddApplication()
            .AddInfrastructure($"Data Source={databasePath}")
            .AddPresentation()
            .AddMauiAdapters(fileLog);

        var app = builder.Build();
        WatchUnhandledExceptions(app.Services);
        return app;
    }
```

Запуск застосунку MAUI проходить однакові кроки на кожній платформі. Платформа створює свою точку входу (на Android — `MainApplication` і `MainActivity`), вона викликає `MauiProgram.CreateMauiApp`, контейнер залежностей створює об'єкт `App`, а `App` створює вікно з першою сторінкою (лістинг 5.54).


Тип `App` отримує оболонку `AppShell` через конструктор. `AppShell` зареєстровано як `Singleton`, бо в застосунку одне вікно і одна оболонка навігації. Сторінки ж зареєстровано як тимчасові: Shell створює нову сторінку щоразу, коли до неї переходять, і разом зі сторінкою контейнер створює нову ViewModel. Так екран, відкритий удруге, не успадковує стану від першого відкриття.


Сама сторінка запуску не має ні панелі навігації, ні вкладок: назва «Запис до спортзалу», індикатор активності, а в разі помилки — її опис і кнопка «Спробувати ще раз». Після успіху Shell переходить на маршрут `//main/schedule`; чому він починається з двох рисок, пояснить розділ 5.15.


Демонстраційні дані створює клас `DemoStudioSeeder`, і створює їх тими самими командами, що й екрани: `AddTrainer`, `AddHall`, `RegisterMember`, `PurchaseMembership`, `ScheduleSession`, `BookSession`. У результаті перший запуск показує тиждень занять із трьома тренерами, двома залами і шістьма клієнтами, а завтрашній пілатес на чотири місця має двох людей у листі очікування. Якби дані вставлялися SQL-скриптом, вони могли б порушити інваріанти домену, а команди проходять усі перевірки. Інтеграційний тест демонстраційних даних (розділ 5.11) стежить, щоб зміна будь-якого правила не зробила перший запуск порожнім.


> **Типова помилка. Три окремі прапорці, що суперечать один одному.**
>
> Симптом: індикатор крутиться поверх повідомлення про помилку або «занять немає» миготить перед кожним завантаженням. Виправлення «ще одним присвоєнням» допомагає до наступного методу, який про нього забуде.
>
> *Як виправити.* Одне значення `PageState`, а прапорці для розмітки (`IsLoading`, `IsEmpty`) лише обчислюються з нього.

<!-- -->

> **Типова помилка. Порожній стан без пояснення.**
>
> «Немає даних» не каже, чому порожньо й що робити. Людина перезавантажує сторінку, перемикає вкладки, дзвонить розробникові.
>
> *Як виправити.* Причина і наступний крок: «На цей день занять не заплановано» з кнопкою «Запланувати заняття». Якщо ввімкнено фільтр, причина інша, і текст має бути іншим.

**Підсумок.** Екран завжди перебуває рівно в одному з чотирьох станів, і кожен каже людині, що сталося й що робити. Помилки не гублять екран і не лишають його заблокованим. Але в стані `Loading` індикатор інколи не крутиться, а стоїть.

### Індикатор, який не крутиться

У лекції 3 ми з'ясували, що екран малює й дотики обробляє один потік, і що `await` відпускає його на час очікування. Сформулюємо точніше.

> **Нагадування, розділ 5.6.** *Потік інтерфейсу* — єдиний потік, якому дозволено створювати й змінювати елементи екрана; дотики, малювання і продовження коду після `await` чекають у його черзі й виконуються по одному.

Слово *єдиний* пояснює, чому не можна змінити напис із будь-якого потоку: платформа заборонила б це винятком. Слово *по одному* пояснює завмирання: поки виконується одна справа, решта стоїть. Уявіть рецепцію з одним адміністратором. Доки він пів години шукає щось у картотеці, черга стоїть, хоч би якими короткими були решта питань.

Напишімо навчальну модель такого потоку: одна черга і один виконавець.

**Лістинг 5.55** — Модель потоку інтерфейсу: одна черга справ (`code/lab/Step4_ScreenThread.cs`)

```csharp
public sealed class ScreenThread : SynchronizationContext, IDisposable
{
    private readonly BlockingCollection<(SendOrPostCallback Work, object? State)> _queue = [];
    private readonly Thread _thread;

    public ScreenThread()
    {
        _thread = new Thread(Run) { IsBackground = true, Name = "екран" };
        _thread.Start();
    }

    public int Id => _thread.ManagedThreadId;

    public override void Post(SendOrPostCallback d, object? state) => _queue.Add((d, state));

    /// <summary>Виконати справу на потоці екрана і дочекатися її завершення.</summary>
    public Task RunAsync(Func<Task> work)
    {
        var done = new TaskCompletionSource();
        Post(async _ =>
        {
            try
            {
                await work();
                done.SetResult();
            }
            catch (Exception ex)
            {
                done.SetException(ex);
            }
        }, null);
        return done.Task;
    }

    public void Dispose() => _queue.CompleteAdding();

    private void Run()
    {
        SetSynchronizationContext(this);
        foreach (var (work, state) in _queue.GetConsumingEnumerable())
        {
            work(state);
        }
    }
}
```

### Асинхронний метод, який не чекає

Тепер важкий запит до SQLite. Метод написано за всіма правилами:

**Лістинг 5.56** — Важкий запит до SQLite (`code/lab/Step4_SlowStudio.cs`)

```csharp
public static class SlowStudio
{
    private const string Heavy = """
        WITH RECURSIVE n(x) AS (SELECT 1 UNION ALL SELECT x + 1 FROM n WHERE x < 1500000)
        SELECT COUNT(*) FROM n;
        """;

    public static async Task<(long Rows, int ThreadId)> CountAsync()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = Heavy;

        var rows = (long)(await command.ExecuteScalarAsync())!;
        return (rows, Environment.CurrentManagedThreadId);
    }
}
```

Поставмо його в чергу екрана, а одразу за ним дотик:

**Лістинг 5.57** — Запит виконується на потоці екрана (`code/lab/Step4_Tests.cs`)

```csharp
public async Task Awaiting_sqlite_still_works_on_the_screen_thread()
{
    using var screen = new ScreenThread();
    var workedOn = 0;

    await screen.RunAsync(async () => workedOn = (await SlowStudio.CountAsync()).ThreadId);

    workedOn.ShouldBe(screen.Id);
}

[Fact]
public async Task Tap_waits_until_the_query_is_finished()
{
    using var screen = new ScreenThread();
    var log = new List<string>();

    var load = screen.RunAsync(async () =>
    {
        await SlowStudio.CountAsync();
        log.Add("дані");
    });
    var tap = screen.RunAsync(() => { log.Add("дотик"); return Task.CompletedTask; });
    await Task.WhenAll(load, tap);

    log.ShouldBe(["дані", "дотик"]);          // екран не реагував, доки працювала база
```

Обидва тести зелені, тобто підтверджують неприємне: запит виконався на потоці екрана, а дотик дочекався його кінця. Пояснення є в документації: SQLite не має асинхронного введення-виведення, тож асинхронні методи `Microsoft.Data.Sqlite` виконуються синхронно [3]. `await` відпускає потік лише тоді, коли є на що чекати збоку: мережа, диск через систему, інший потік. Тут чекати нема на кого, роботу робить сам потік, який питав.

Виправлення одне слово: віддати роботу іншому потокові.

**Лістинг 5.58** — Task.Run звільняє екран (`code/lab/Step4_Tests.cs`)

```csharp
public async Task Task_run_frees_the_screen_and_returns_to_it()
{
    using var screen = new ScreenThread();
    var log = new List<string>();
    int workedOn = 0, continuedOn = 0;

    var load = screen.RunAsync(async () =>
    {
        workedOn = (await Task.Run(SlowStudio.CountAsync)).ThreadId;
        continuedOn = Environment.CurrentManagedThreadId;
        log.Add("дані");
    });
    var tap = screen.RunAsync(() => { log.Add("дотик"); return Task.CompletedTask; });
    await Task.WhenAll(load, tap);

    log.ShouldBe(["дотик", "дані"]);          // дотик оброблено, поки база працює
    workedOn.ShouldNotBe(screen.Id);
    continuedOn.ShouldBe(screen.Id);          // після await ми знову на екрані
}
```

Рисунки 5.42 і 5.43 показують різницю двома способами: хто що робить і скільки це триває. Загальний час не зменшився. Змінилося те, що екран увесь цей час живий.

![Рисунок 5.42 — Запит на потоці екрана і у фоновому потоці](figures/g6-14.png){width=4.8in}

![Рисунок 5.43 — Той самий запит у часі](figures/g6-15.png){width=6in}

> **Поясніть своїми словами.** Останній рядок тесту перевіряє, що після `await Task.Run(…)` код знову на потоці екрана. Чому це обов'язково, якщо наступним рядком ми присвоюємо `Sessions`?

<!-- -->

> **Типова помилка. Вважати, що await сам переносить роботу у фон.**
>
> Симптом: код із `await` на кожному рядку, а екран завмирає. На комп'ютері розробника база маленька, і завмирання не помітно; на планшеті з річною базою його видно всім.
>
> *Як виправити.* Спитайте, хто насправді виконує роботу. Для мережі досить `await`. Для SQLite і важких обчислень потрібен `Task.Run`, і робити це слід в одному місці, а не в кожній ViewModel.

### Робимо: обгортка над ISender

Де це одне місце? Усі звернення до ядра йдуть крізь порт `ISender`. Обгортка над ним, яка сама реалізує `ISender`, перенесе кожну операцію у фоновий потік, і жодна ViewModel цього не помітить.

**Лістинг 5.59** — Кожна операція йде у фоновий потік (`code/responsive/BackgroundSender.cs`)

```csharp
public sealed class BackgroundSender(ISender inner) : ISender
{
    public Task<Result> SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand =>
        Task.Run(() => inner.SendAsync(command, cancellationToken), cancellationToken);

    public Task<Result<TResult>> SendAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand<TResult> =>
        Task.Run(() => inner.SendAsync<TCommand, TResult>(command, cancellationToken), cancellationToken);

    public Task<Result<TResult>> QueryAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
        where TQuery : IQuery<TResult> =>
        Task.Run(() => inner.QueryAsync<TQuery, TResult>(query, cancellationToken), cancellationToken);
}
```

Такий прийом, коли обгортка має той самий інтерфейс і додає одну властивість, називають *декоратором*. Тест у теці `code/responsive` перевіряє дві обіцянки: запит виконується не на потоці екрана, відповідь повертається на нього. В основному рішенні декоратор ще не під'єднано, бо запити на один день короткі. Під'єднати його — вправа 3 наприкінці частини, і вам знадобиться змінити рівно один рядок реєстрації.

## 5.15 Навігація GymBooking

ViewModel заняття вже двічі сказала «відкрий сторінку» і один раз «спитай людину». Обидві послуги ми взяли в борг. Час їх зробити.

### Маршрут замість сторінки

ViewModel не може назвати клас сторінки, бо його немає в її проєкті. Зате може назвати адресу. Два рядки, які роблять усю роботу:

```csharp
Routing.RegisterRoute("session", typeof(SessionDetailsPage));      // десь у MAUI
await Shell.Current.GoToAsync("session", new Dictionary<string, object> { ["sessionId"] = id });
```

> **Нагадування, розділ 4.4.** *Shell* — контейнер верхнього рівня в .NET MAUI, що описує візуальну ієрархію застосунку (вкладки, бічне меню) і надає навігацію за маршрутами, подібними до URI. Кожна сторінка має маршрут, а перехід до неї виконується викликом `Shell.Current.GoToAsync("маршрут")` з необов'язковими параметрами.

До появи Shell навігацію в `Xamarin.Forms` будували зі стеків `NavigationPage`, вкладок `TabbedPage` і бічних меню `FlyoutPage`, вкладаючи їх одне в одне. Кожен перехід вимагав посилання на конкретний об'єкт сторінки: `Navigation.PushAsync(new SessionDetailsPage(...))`. Shell замінює це адресацією: ViewModel каже «перейди до `session` з параметром `sessionId`», а Shell сам створює сторінку, передає параметри і показує її в правильному місці ієрархії. Саме адресація робить можливим порт `INavigator` (розділ 5.11): маршрут — це рядок, і ViewModel може оперувати ним, не знаючи жодного типу MAUI.


Звичайний сайт працює так само: посилання містить адресу, а не сторінку, і хто відкриє адресу, вирішує сервер.

### Порт навігації

Лишилося сховати `Shell.Current` за портом, як ми робили з базою.

Порт навігації складається з двох інтерфейсів і статичного класу з маршрутами (лістинг 5.60).


**Лістинг 5.60** — Навігація мовою застосунку (`src/GymBooking.Presentation/Services/INavigator.cs`)

```csharp
public interface INavigator
{
    Task GoToAsync(string route, IReadOnlyDictionary<string, object>? parameters = null);

    Task GoBackAsync();
}

/// <summary>
/// ViewModel, що приймає параметри навігації. Сторінка MAUI передає їй словник
/// з <c>IQueryAttributable</c>, тож сама ViewModel про MAUI нічого не знає.
/// </summary>
public interface INavigationTarget
{
    void ApplyParameters(IReadOnlyDictionary<string, object> parameters);
}

/// <summary>Маршрути застосунку. Абсолютний маршрут (з «//») замінює весь стек сторінок.</summary>
public static class Routes
{
    public const string Schedule = "//main/schedule";
    public const string Members = "//main/members";
    public const string Studio = "//main/studio";
    public const string SessionDetails = "session";
    public const string NewSession = "new-session";
    public const string MemberPicker = "member-picker";
    public const string MemberDetails = "member";
    public const string RegisterMember = "new-member";
    public const string PurchaseMembership = "new-membership";
    public const string NewTrainer = "new-trainer";
    public const string NewHall = "new-hall";

    public const string SessionIdParameter = "sessionId";
    public const string MemberIdParameter = "memberId";
```

Маршрути — це рядки, і тут легко зробити друкарську помилку, яку компілятор не помітить. Тому вони живуть в одному місці, і ті самі константи використовують ViewModels і `AppShell` під час реєстрації маршрутів. Два маршрути починаються з `//`: це абсолютні маршрути до вкладок, які замінюють увесь стек навігації. Решта — відносні: сторінка відкривається поверх поточної, і кнопка «Назад» повертає до попередньої.

Імена маршрутів навмисно не вкладені одне в одне. Перший варіант коду мав маршрути `session` і `session/new`, які добре читаються, але Shell розбирає маршрут по сегментах, і другий маршрут може збігтися з першим. Плоскі імена з дефісом (`new-session`) цієї неоднозначності не мають.

### Карта екранів

GymBooking має дванадцять сторінок. Вони утворюють дві групи. Сторінки верхнього рівня оголошено в `AppShell.xaml`: екран запуску і панель із трьома вкладками. Решту сторінок зареєстровано як маршрути в `AppShell.xaml.cs`; вони відкриваються поверх вкладки, з якої до них перейшли, і мають кнопку «Назад» (рисунок 5.44).


![Рисунок 5.44 — Карта екранів GymBooking: під кожним екраном його маршрут](figures/g6-21.png){width=6.2in}

> **Як читати цю схему.** Прямокутник — екран, під назвою його маршрут. Виділено вкладки: між ними переходять унизу екрана. Суцільна стрілка відкриває екран поверх попереднього, пунктирна замінює його.

**Лістинг 5.61** — Верхній рівень: екран запуску і вкладки (`src/GymBooking.Maui/AppShell.xaml`)

```xml
<ShellContent Route="startup" ContentTemplate="{DataTemplate startup:StartupPage}" />

<TabBar Route="main">
    <Tab Title="Розклад" Icon="tab_schedule.png" Route="schedule">
        <ShellContent ContentTemplate="{DataTemplate schedule:SchedulePage}" />
    </Tab>
    <Tab Title="Клієнти" Icon="tab_members.png" Route="members">
        <ShellContent ContentTemplate="{DataTemplate members:MembersPage}" />
    </Tab>
    <Tab Title="Студія" Icon="tab_studio.png" Route="studio">
        <ShellContent ContentTemplate="{DataTemplate studio:StudioPage}" />
    </Tab>
</TabBar>
```

**Лістинг 5.62** — Решта сторінок відкривається за маршрутом (`src/GymBooking.Maui/AppShell.xaml.cs`)

```csharp
public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Маршрути беруться з Presentation.Routes: ViewModel і Shell не можуть розійтися в назвах.
        // Сторінки створює контейнер залежностей, тож кожна отримує свою ViewModel через конструктор.
        Routing.RegisterRoute(Routes.SessionDetails, typeof(SessionDetailsPage));
        Routing.RegisterRoute(Routes.NewSession, typeof(NewSessionPage));
        Routing.RegisterRoute(Routes.MemberPicker, typeof(MemberPickerPage));
        Routing.RegisterRoute(Routes.MemberDetails, typeof(MemberDetailsPage));
        Routing.RegisterRoute(Routes.RegisterMember, typeof(RegisterMemberPage));
        Routing.RegisterRoute(Routes.PurchaseMembership, typeof(PurchaseMembershipPage));
        Routing.RegisterRoute(Routes.NewTrainer, typeof(NewTrainerPage));
        Routing.RegisterRoute(Routes.NewHall, typeof(NewHallPage));
    }
}
```

Кілька рішень у цьому лістингу варто пояснити.

- **`ContentTemplate`, а не `Content`.** `DataTemplate` означає, що сторінку буде створено, коли до неї вперше перейдуть, а не під час запуску застосунку. Інші вкладки не створюються, доки людина їх не відкриє.

- **Бічне меню вимкнено.** У застосунку три рівноправні секції, і вкладки внизу показують їх одночасно. Бічне меню ховає навігацію за додатковим дотиком і виправдане, коли секцій п'ять і більше.

- **Екран запуску поза вкладками.** Він не має ні панелі вкладок, ні заголовка (`Shell.TabBarIsVisible="False"`, `Shell.NavBarIsVisible="False"`): поки база не готова, людині нікуди переходити.

- **Назви маршрутів беруться з `Routes`.** Клас `Routes` живе в Presentation, і ним користуються і ViewModels, і `AppShell`. Розійтися в назві маршруту неможливо: друкарська помилка стане помилкою компіляції.

### Кнопка «Назад» і стек

Маршрут, що починається з `//`, — *абсолютний*: він описує місце в ієрархії від кореня і замінює весь стек навігації. Маршрут без `//` — *відносний*: сторінка додається поверх поточного стека. Маршрут `..` означає повернення на одну сторінку назад, а `../member` — повернення і одразу перехід до `member`, тобто заміну поточної сторінки іншою. Таблиця 5.30 показує, як ці форми використано в GymBooking.


Щоб передбачити, куди поведе «Назад», досить трьох правил. Запишімо їх кодом і перевіримо на реєстрації клієнта:

**Лістинг 5.63** — Модель стека навігації та три маршрути (`code/lab/Step6_RouteStack.cs`)

```csharp
namespace GymBooking.Screens.Lab.Step6;

/// <summary>
/// Модель правил маршруту Shell: «//» замінює стек, «..» знімає верхню сторінку, решта кладе нову.
/// Справжній Shell робить більше; цих трьох правил досить, щоб передбачити кнопку «Назад».
/// </summary>
public sealed class RouteStack
{
    private readonly List<string> _pages = [];

    public IReadOnlyList<string> Pages => _pages;

    public void GoTo(string route)
    {
        if (route.StartsWith("//", StringComparison.Ordinal))
        {
            _pages.Clear();
            _pages.Add(route.Split('/')[^1]);
            return;
        }

        foreach (var segment in route.Split('/'))
        {
            if (segment == "..")
            {
                _pages.RemoveAt(_pages.Count - 1);
            }
            else
            {
                _pages.Add(segment);
            }
        }
    }
}

public class RouteStackTests
{
    [Fact]
    public void Plain_route_leaves_the_filled_form_under_the_card()
    {
        var shell = new RouteStack();
        shell.GoTo("//main/members");
        shell.GoTo("new-member");
        shell.GoTo("member");

        shell.Pages.ShouldBe(["members", "new-member", "member"]);
    }

    [Fact]
    public void Dots_replace_the_form_with_the_card()
    {
        var shell = new RouteStack();
        shell.GoTo("//main/members");
        shell.GoTo("new-member");
        shell.GoTo("../member");

        shell.Pages.ShouldBe(["members", "member"]);
    }

    [Fact]
    public void Absolute_route_forgets_the_startup_page()
    {
        var shell = new RouteStack();
        shell.GoTo("startup");
        shell.GoTo("//main/schedule");

        shell.Pages.ShouldBe(["schedule"]);
    }
}
```

Рисунок 5.45 порівнює два маршрути, які відрізняються трьома символами.

![Рисунок 5.45 — Стек після реєстрації клієнта: `member` і `../member`](figures/g6-22.png){width=5.4in}

| Перехід | Маршрут | Вигляд маршруту | Що бачить людина після «Назад» |
|:----------|:------------|:--------|:--------------|
| Запуск → розклад | `//main/schedule` | Абсолютний | Вихід із застосунку: екрана запуску в стеку вже немає |
| Розклад → заняття | session + sessionId | Відносний | Розклад |
| Заняття → вибір клієнта  | member-picker + sessionId | Відносний | Заняття (після запису вибір закривається сам) |
| Розклад → нове заняття | new-session | Відносний | Розклад (після збереження форма закривається сама) |
| Клієнти → картка клієнта | member + memberId | Відносний | Список клієнтів |
| Новий клієнт → картка | `../member` + memberId | Заміна | Список клієнтів, а не порожня форма реєстрації |
| Картка → новий абонемент | new-membership + memberId | Відносний | Картка клієнта |

Таблиця 5.30 — Переходи в GymBooking

Рядок «Новий клієнт → картка» — приклад того, як вибір маршруту впливає на досвід людини. Після реєстрації клієнта застосунок показує його картку, щоб адміністратор одразу продав абонемент. Якби картку відкрили відносним маршрутом `member`, стек був би «Клієнти → Новий клієнт → Картка», і кнопка «Назад» повернула б людину до вже заповненої форми реєстрації. Повторне натискання «Зберегти» на ній спробувало б зареєструвати того самого клієнта вдруге, і домен відповів би помилкою BR-13 про зайнятий номер. Маршрут `../member` замінює форму карткою: стек стає «Клієнти → Картка», і форма зникає, щойно виконала свою роботу.


У коді ViewModel це один рядок: перехід за маршрутом `"../" + Routes.MemberDetails`.

Так само екран запуску переходить до розкладу абсолютним маршрутом. Екран запуску — не місце, куди можна повернутися, а етап, який проходять один раз. Якби він лишався в стеку, системна кнопка «Назад» на Android показала б людині знову екран підготовки бази.


Кожна вкладка Shell має власний стек навігації. Якщо адміністратор відкрив заняття на вкладці «Розклад», перейшов на вкладку «Клієнти», а потім повернувся, він побачить те саме заняття, а не початок розкладу. Це відповідає очікуванням користувачів мобільних застосунків: вкладка — окреме робоче місце, а не кнопка «На головну».

Системна кнопка «Назад» на Android і жест повернення на iOS обробляються Shell без участі коду застосунку: вони знімають верхню сторінку зі стека поточної вкладки. У GymBooking немає жодного перевизначення `OnBackButtonPressed`. Таке перевизначення іноді додають, щоб запитати «Вийти без збереження?», але воно варте зусиль лише для довгих форм. Форми GymBooking короткі (найдовша — сім полів), а дані, введені помилково, легше ввести знову, ніж щоразу відповідати на запитання при виході.

### Що передавати з маршрутом

ViewModel передає параметри як словник: `{ ["sessionId"] = card.Id }`. Шлях від словника до ViewModel наступної сторінки складається з трьох ланок. Перша — адаптер, який передає словник у Shell (лістинг 5.64).


**Лістинг 5.64** — Адаптер навігації на Shell (`src/GymBooking.Maui/Services/ShellNavigator.cs`)

```csharp
internal sealed class ShellNavigator : INavigator
{
    public Task GoToAsync(string route, IReadOnlyDictionary<string, object>? parameters = null) =>
        MainThread.InvokeOnMainThreadAsync(() => parameters is null
            ? Shell.Current.GoToAsync(route)
            // ShellNavigationQueryParameters одноразові: при поверненні «Назад» Shell не передасть їх знову.
            : Shell.Current.GoToAsync(route, new ShellNavigationQueryParameters(parameters)));

    public Task GoBackAsync() => MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync(".."));
}
```

Друга ланка — базова сторінка з лістингу 5.73: Shell віддає словник її методу `ApplyQueryAttributes`, а вона пересилає його ViewModel. Третя — сама ViewModel, яка бере зі словника те, що їй потрібно:

**Лістинг 5.65** — ViewModel бере з маршруту ідентифікатор (`src/GymBooking.Presentation/ViewModels/Schedule/SessionDetailsViewModel.cs`)

```csharp
public void ApplyParameters(IReadOnlyDictionary<string, object> parameters)
{
    ArgumentNullException.ThrowIfNull(parameters);
    if (parameters.TryGetValue(Routes.SessionIdParameter, out var value) && value is Guid id)
    {
        _sessionId = id;
    }
}
```

Перевірка `value is Guid id` охороняє від чужого типу в словнику: якщо хтось передасть рядок, поле лишиться порожнім, і екран покаже «заняття не знайдено» замість винятку. Рисунок 5.46 простежує параметр від дотику до нового екрана.

![Рисунок 5.46 — Від дотику до картки заняття](figures/g6-23.png){width=6.2in}

Shell уміє передати параметри безпосередньо у ViewModel, якщо та реалізує `IQueryAttributable`. GymBooking цього не робить, бо `IQueryAttributable` — тип MAUI, а проєкт Presentation не посилається на MAUI (розділ 5.12). Тому ViewModel реалізує власний інтерфейс `INavigationTarget`, а переклад між двома інтерфейсами робить базова сторінка. Ціна — один метод на дев'ять рядків; виграш — ViewModels тестуються без MAUI і перевіряються архітектурним тестом.

Тип `ShellNavigationQueryParameters` теж обрано свідомо. Звичайний словник Shell передає сторінці щоразу, коли вона стає активною, зокрема після повернення з наступної сторінки. `ShellNavigationQueryParameters` передається один раз, під час переходу вперед. Для GymBooking різниця невелика, бо параметри — лише ідентифікатори, але для параметрів, що запускають дію, повторна передача стала б помилкою.

Нарешті, параметром завжди є ідентифікатор, а не об'єкт. ViewModel розкладу має `SessionCardViewModel` з назвою, часом і кількістю місць, але передає заняттю лише `Guid`. Сторінка заняття сама завантажує свіжі дані. Об'єкт, переданий між екранами, — це знімок стану на момент переходу: якщо за цей час хтось записався на заняття, картка показала б застарілу кількість місць, а дії над нею наштовхнулися б на конфлікт конкурентності. Ідентифікатор не застаріває.


Зауважте також, що параметр лишається об'єктом, а не рядком в адресі: ViewModel отримує готове значення `Guid` і не розбирає текст.

> **Типова помилка. Передати маршрутом цілий об'єкт замість Id.**
>
> Передати `SessionCardViewModel` зручно: наступний екран одразу має назву й час. Але це знімок, зроблений у мить переходу. Поки адміністратор дивиться на картку, хтось записався, і дії над старими даними закінчаться конфліктом версій.
>
> *Як виправити.* Передавайте ідентифікатор, а дані нехай екран читає сам. Ідентифікатор не застаріває.

### Порт діалогів

Є ще одне, чого ViewModel хоче від екрана: спитати людину.

Порт `IDialogService` має чотири методи, і кожен відповідає окремому виду зворотного зв'язку. Вибір між ними — рішення дизайну взаємодії, тому таблиця 5.31 формулює правило для кожного.


| Метод | Вид зворотного зв'язку | Коли застосовувати | Приклад у GymBooking |
|:--------|:----------|:------------|:------------|
| `ToastAsync` | Коротке повідомлення, що зникає саме | Успіх дії, після якої екран уже показує новий стан | «Заняття заплановано» |
| `AlertAsync` | Модальне повідомлення з однією кнопкою | Дію не виконано, і людина має це помітити | «Дані щойно змінилися» |
| `ConfirmAsync` | Модальне питання з двома варіантами | Дія з наслідками, які важко скасувати | Скасування запису зі списанням візиту, неявка |
| `PromptAsync`  | Модальне поле введення | Для дії потрібне одне коротке значення | Причина скасування заняття (до 200 символів)  |

Таблиця 5.31 — Методи `IDialogService` і правила їх застосування

Текст підтвердження формулює наслідок, а не дію. Діалог «Скасувати запис?» для пізнього скасування попереджає, що візит спишеться з абонемента, а кнопка підтвердження називає дію («Скасувати запис»), а не безлике «Так». Людина, яка читає лише кнопки, все одно розуміє, що станеться.


Адаптер `MauiDialogService` викликає методи `DisplayAlertAsync` і `DisplayPromptAsync` поточної оболонки Shell у потоці інтерфейсу, а для `ToastAsync` на Android використовує системний Toast (лістинг 5.66). На інших платформах коротке повідомлення лише озвучується читачем екрана; це свідоме спрощення навчального проєкту, основна ціль якого — Android.


**Лістинг 5.66** — Адаптер діалогів (`src/GymBooking.Maui/Services/MauiDialogService.cs`)

```csharp
internal sealed class MauiDialogService : IDialogService
{
    private const string Dismiss = "Зрозуміло";

    public Task AlertAsync(string title, string message) =>
        MainThread.InvokeOnMainThreadAsync(() => Shell.Current.DisplayAlertAsync(title, message, Dismiss));

    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel = "Скасувати") =>
        MainThread.InvokeOnMainThreadAsync(() => Shell.Current.DisplayAlertAsync(title, message, accept, cancel));

    public Task<string?> PromptAsync(string title, string message, string accept, string placeholder, int maxLength) =>
        MainThread.InvokeOnMainThreadAsync(async () => (string?)await Shell.Current.DisplayPromptAsync(
            title, message, accept, "Скасувати", placeholder, maxLength, Keyboard.Text));

    public Task ToastAsync(string message) => MainThread.InvokeOnMainThreadAsync(() =>
    {
#if ANDROID
        // Toast на Android озвучує TalkBack, тож окреме оголошення не потрібне.
        Android.Widget.Toast.MakeText(Platform.AppContext, message, Android.Widget.ToastLength.Short)?.Show();
#else
        SemanticScreenReader.Announce(message);
#endif
    });
}
```

Виклик `MainThread.InvokeOnMainThreadAsync` потрібен, бо після `await` у сценарії продовження може виконуватися не в потоці інтерфейсу, а елементи керування на всіх платформах доступні лише з нього. Адаптер бере цю турботу на себе, і ViewModel не потрібно знати, у якому потоці вона опинилася.


Діалог підтвердження — дорогий інструмент. Він коштує додаткового дотику, а діалоги, що з'являються після кожної дії, люди дуже швидко привчаються підтверджувати не читаючи. Тоді він перестає захищати саме тоді, коли захист потрібен. Тому GymBooking розрізняє дії за їхніми наслідками (таблиця 5.32).


| Дія | Наслідки | До дії | Після дії |
|:--------|:----------|:--------------|:--------------|
| Записати клієнта | Легко скасувати | Нічого | Спливне повідомлення; якщо місць немає — позиція в листі очікування |
| Позначити візит або неявку | Списує візит з абонемента | Для візиту нічого; для неявки діалог, що називає наслідок. Кнопки з'являються, коли заняття почалося або вже завершилося | Спливне повідомлення; статус у рядку змінюється |
| Скасувати запис вчасно | Візит не списується | Діалог: місце автоматично отримає перший із листа очікування | Спливне повідомлення; перший із листа очікування переходить у записаних |
| Скасувати запис пізно | Візит спишеться (правило домену) | Банер на сторінці і діалог, що називає наслідок | Спливне повідомлення |
| Скасувати заняття | Зачіпає всіх записаних; не скасовується | Запитання причини; порожня причина скасовує дію | Спливне повідомлення; банер із причиною на сторінці заняття |

Таблиця 5.32 — Зворотний зв'язок для дій різної ваги

Запитання причини скасування заняття виконує подвійну роль. Воно збирає дані, які вимагає домен (причина є частиною події скасування), і водночас слугує підтвердженням, яке неможливо пройти автоматично: щоб скасувати заняття, треба написати, чому. Такий прийом сильніший за кнопку «Так, скасувати», і виправданий лише для найсерйознішої дії в застосунку.


> **Поясніть своїми словами.** Запис клієнта не питає підтвердження, а скасування запису питає. Обидві дії змінюють базу. За якою ознакою ми їх розрізнили?

**Що маєте побачити.** Три тести `RouteStackTests` зелені. У застосунку зареєструйте клієнта: відкриється його картка, а «Назад» поверне до списку, не до заповненої форми.

**Підсумок.** ViewModel називає адресу й ідентифікатор, адаптер знає, як туди дістатися. Вигляд стека після переходу — така сама частина поведінки, як і напис на кнопці. Тепер відкриймо сторінку й подивимося, з чого вона зроблена.

## 5.16 Пошук клієнта й порядок відповідей

Планшет повільний. Марина торкнулася вівторка, передумала і торкнулася середи. На стрічці середа, а під нею заняття вівторка. Код кожної команди правильний, помилка живе *між* ними.

### Екран, який вірить усім

**Лістинг 5.67** — Екран показує кожну відповідь (`code/lab/Step5_DayScreens.cs`)

```csharp
public sealed class TrustingDayScreen(Func<string, Task<string>> load)
{
    public string SelectedDay { get; private set; } = "";

    public string Shown { get; private set; } = "";

    public async Task SelectAsync(string day)
    {
        SelectedDay = day;
        Shown = await load(day);
    }
}
```

Щоб відтворити несправність, тест сам вирішує, яка відповідь прийде першою. Для цього є `TaskCompletionSource`: завдання, яке завершиться тоді, коли ми скажемо.

**Лістинг 5.68** — Вівторок під середою, завжди і на будь-якому комп'ютері (`code/lab/Step5_Tests.cs`)

```csharp
public async Task Trusting_screen_shows_tuesday_under_wednesday()
{
    var slow = new ManualAnswers();
    var screen = new TrustingDayScreen(slow.AskAsync);

    await AskTwoDaysAsync(screen.SelectAsync, slow);

    screen.SelectedDay.ShouldBe("середа");
    screen.Shown.ShouldBe("заняття вівторка");
}

[Fact]
public async Task Versioned_screen_ignores_the_late_answer()
{
    var slow = new ManualAnswers();
    var screen = new VersionedDayScreen(slow.AskAsync);

    await AskTwoDaysAsync(screen.SelectAsync, slow);

    screen.Shown.ShouldBe("заняття середи");
}

private static async Task AskTwoDaysAsync(Func<string, Task> select, ManualAnswers slow)
{
    var tuesday = select("вівторок");
    var wednesday = select("середа");
    slow.Answer("середа", "заняття середи");       // друга відповідь прийшла першою
    slow.Answer("вівторок", "заняття вівторка");
    await Task.WhenAll(tuesday, wednesday);
}

/// <summary>Джерело, яке відповідає лише тоді, коли скаже тест.</summary>
```

Жодних `Task.Delay`: на завантаженому сервері затримки переплутаються, і тест падатиме раз на тиждень без причини.

> **Нагадування, розділ 5.6.** *Стан гонитви* (race condition) в інтерфейсі — ситуація, за якої результат на екрані залежить від порядку завершення незалежних асинхронних операцій, а цей порядок не збігається з порядком, у якому людина їх розпочала. *Застаріла відповідь* — відповідь на запит, яка надійшла тоді, коли людина вже хоче бачити щось інше.


Розглянемо екран розкладу. Людина відкриває понеділок, торкається «Вт» і майже одразу «Ср». ViewModel надсилає два запити `GetSchedule`. Чи гарантовано, що відповідь за вівторок прийде першою? Ні, і на це є щонайменше три причини.

1.  **Незалежні області залежностей.** `ScopedSender` створює для кожного повідомлення окрему область залежностей (розділ 5.11), а отже окремий `DbContext` і окреме з'єднання з SQLite. Два запити не стоять в одній черзі: вони виконуються паралельно.

2.  **Паралельне читання в SQLite.** У режимі журналу WAL (лекція 2) читачі не блокують один одного, тож база не впорядковує запити за часом їх надходження.

3.  **Різна вартість запитів.** Вівторок може мати більше занять, записів і листів очікування, ніж середа. Важчий запит завершується пізніше, навіть якщо почався раніше.

Якби ViewModel просто записувала у `Sessions` кожну відповідь, що прийшла, то в сценарії рисунка 5.47 на екрані спершу з'явилися б заняття середи, а потім їх замінили б заняття вівторка. Виділеною залишилася б кнопка «Ср», а під нею був би розклад іншого дня. Така помилка особливо підступна: вона не відтворюється на швидкому пристрої розробника і не залишає слідів у журналі, бо з погляду коду нічого не зламалося.

### Чи я досі останній?

Виправлення — одне число. Кожне запитання отримує номер, а відповідь перед показом перевіряє, чи її номер досі останній.

**Лістинг 5.69** — Екран показує лише відповідь на останнє запитання (`code/lab/Step5_DayScreens.cs`)

```csharp
public sealed class VersionedDayScreen(Func<string, Task<string>> load)
{
    private int _version;

    public string SelectedDay { get; private set; } = "";

    public string Shown { get; private set; } = "";

    public async Task SelectAsync(string day)
    {
        var version = ++_version;                 // мій номер
        SelectedDay = day;
        var answer = await load(day);
        if (version == _version)                  // чи я досі останній?
        {
            Shown = answer;
        }
    }
}
```

![Рисунок 5.47 — Дві відповіді, з яких доречна одна](figures/g6-17.png){width=4.6in}

У застосунку це той самий лічильник `_loadVersion` із лістингу 5.50, який ми обіцяли пояснити.

У лістингу три деталі, кожна з яких важлива.

- **Номер захоплено до `await`.** Змінна `version` — це знімок лічильника в момент старту. Поле `_loadVersion` після `await` може бути вже іншим, і саме ця різниця сигналізує про застарілість.

- **Параметри захоплено до `await`.** День і фільтр читаються одразу, а не всередині лямбди після очікування. Інакше запит, розпочатий для вівторка, міг би прочитати вже вибрану середу і ввести в оману власну перевірку.

- **Застаріла відповідь повертає `Result.Success()`.** Вона не змінює ні `Sessions`, ні `State`, і не показує помилку. Якщо запит за вівторок завершився збоєм, повідомлення «не вдалося завантажити» під виділеною середою було б так само хибним, як і чужі заняття. Індикатор завантаження при цьому залишається на екрані: його прибере новіший запит, коли той завершиться.

Звернімо увагу на атрибут команди вибору дня: `[RelayCommand(AllowConcurrentExecutions = true)]`. За замовчуванням `AsyncRelayCommand` не дозволяє паралельних виконань: поки задача триває, `CanExecute` повертає `false`, і MAUI автоматично вимикає кнопку, прив'язану до команди. Для дій, що змінюють дані, це бажана поведінка. Для навігації між днями — ні: поки вантажиться вівторок, кнопки інших днів були б сірими, і людина не змогла б передумати. Тому паралельні виконання тут дозволено свідомо, а коректність забезпечує лічильник версій. Це типовий приклад того, як вибір механізму залежить від природи дії: читання можна перебивати, зміну — ні.

Тест на гонитву має бути детермінованим. Покладатися на `Task.Delay` з різними інтервалами не можна: на завантаженому сервері CI порядок завершення може змінитися, і тест стане нестабільним. Натомість тест керує порядком відповідей вручну за допомогою `TaskCompletionSource` — об'єкта, що створює задачу, завершення якої контролює сам тест (лістинг 5.70).


**Лістинг 5.70** — Той самий тест для справжнього розкладу (`tests/GymBooking.Presentation.Tests/ScheduleViewModelTests.cs`)

```csharp
public async Task Late_answer_for_a_previous_day_does_not_overwrite_the_selected_day()
{
    var ui = new Ui();
    var answers = new Dictionary<DateOnly, TaskCompletionSource<object>>();
    ui.Sender.OnAsync<GetSchedule>(q =>
    {
        answers[q.From] = new TaskCompletionSource<object>();
        return answers[q.From].Task;
    });
    var vm = Create(ui);

    var tuesday = vm.SelectDayCommand.ExecuteAsync(vm.Days[1]);
    var wednesday = vm.SelectDayCommand.ExecuteAsync(vm.Days[2]);

    // Середа відповідає першою, вівторок запізнюється.
    answers[vm.Days[2].Date].SetResult(Result.Success<IReadOnlyList<SessionSummaryDto>>(
        [Session("Середа", new DateTimeOffset(2027, 2, 3, 16, 0, 0, TimeSpan.Zero))]));
    answers[vm.Days[1].Date].SetResult(Result.Success<IReadOnlyList<SessionSummaryDto>>(
        [Session("Вівторок", new DateTimeOffset(2027, 2, 2, 16, 0, 0, TimeSpan.Zero))]));
    await Task.WhenAll(tuesday, wednesday);

    vm.SelectedDay.ShouldBe(vm.Days[2]);
    vm.Sessions.ShouldHaveSingleItem().Title.ShouldBe("Середа");
    vm.Days.Count(d => d.IsSelected).ShouldBe(1);
}
```

Остання перевірка в тесті стосується іншого інваріанту екрана: виділеним має бути рівно один день. Вона захищає від регресії, за якої хтось змінив би `SelectDayAsync` і забув зняти виділення з попереднього дня.


> **Поясніть своїми словами.** Застаріла відповідь повертає `Result.Success()`, а не помилку. Що побачила б людина, якби запит за вівторок закінчився збоєм, а ми чесно показали б цей збій?

### Лічильник чи скасування

Уважний читач запитає, чому застарілі запити не скасовуються через `CancellationToken`, адже всі методи диспетчера його приймають. Скасування справді має перевагу: воно не лише ігнорує відповідь, а й зупиняє роботу бази. Таблиця 5.33 порівнює обидва підходи.


| Критерій | Лічильник версій | `CancellationTokenSource` |
|:----------|:------------|:--------------|
| Що відбувається із застарілим запитом | Виконується до кінця, відповідь ігнорується | Переривається, база припиняє роботу |
| Ресурс, яким володіє ViewModel | Ціле число | `IDisposable`-об'єкт, який треба звільняти |
| Наслідок для класу | Жодного | ViewModel має реалізувати `IDisposable` (правило аналізатора CA1001) |
| Наслідок для контейнера | Жодного | Контейнер зберігає посилання на кожен `IDisposable`-об'єкт з тимчасовим часом життя до знищення своєї області, тобто фактично весь час роботи застосунку |
| Тестування | Пряма перевірка значень | Потрібно перевіряти ще й те, що токен скасовано і звільнено |
| Доречно, коли | Запити короткі, локальні | Запити довгі: мережа, великі звіти, експорт |

Таблиця 5.33 — Лічильник версій і токен скасування

Для GymBooking запит розкладу на один день до локальної SQLite займає мілісекунди, і економія від переривання мізерна. Натомість `CancellationTokenSource` зробив би кожну ViewModel власником ресурсу, який треба звільняти, а контейнер тримав би тимчасові `IDisposable`-об'єкти до закриття вікна. Лічильник версій вирішує задачу коректності за ціною одного цілого числа. Якщо студія колись додасть другий планшет і сервер, для мережевих запитів доцільно буде поєднати обидва механізми: токен економить трафік, а версія гарантує, що на екран потрапить лише остання відповідь.

### Пошук під час набору

Екран клієнтів шукає людей одразу під час набору, без кнопки «Знайти». Якби кожна літера запускала запит, слово «Шевчук» породило б шість запитів, п'ять з яких нікому не потрібні, а список на екрані змінювався б шість разів поспіль. Стандартне рішення — дочекатися, поки людина зробить паузу.

> **Нагадування, розділ 5.6.** *Debounce* (укр. «гасіння брязкоту», за аналогією з механічними контактами, що кілька разів замикаються при одному натисканні) — прийом, за якого операція виконується лише тоді, коли потік подій стих на заданий інтервал. Кожна нова подія скасовує очікування, розпочате попередньою.

Його часто плутають із *throttle* — обмеженням частоти, за якого операція виконується не частіше ніж раз на інтервал, навіть якщо події надходять безперервно. Таблиця 5.34 порівнює ці прийоми.


Рисунок 5.48 показує, що змінює пауза.

![Рисунок 5.48 — Шість запитів і один: пауза після останньої літери](figures/g6-18.png){width=6in}

| Прийом | Коли виконується операція | Кількість запитів на «Шевчук» | Де доречний |
|:--------|:----------|:--------|:------------|
| Без затримки | На кожну подію | 6 | Локальна фільтрація вже завантаженого списку в пам'яті |
| Debounce, 300 мс | Через 300 мс після останньої події | 1 (якщо людина друкує без пауз) | Пошук у базі чи в мережі під час набору |
| Throttle, 300 мс | Не частіше ніж раз на 300 мс | 2–3 | Прокручування, зміна розміру вікна, відстеження пальця |
| Кнопка «Знайти»  | Лише за явною дією | 1 | Дорогі запити, складні фільтри з кількох полів |

Таблиця 5.34 — Способи реагувати на часті події

GymBooking реалізує debounce без сторонніх бібліотек, тим самим лічильником версій, що й у розкладі (лістинг 5.71).


**Лістинг 5.71** — Пошук із паузою (`src/GymBooking.Presentation/ViewModels/Members/MemberSearchViewModel.cs`)

```csharp
    partial void OnSearchTextChanged(string value)
    {
        OnPropertyChanged(nameof(EmptyMessage));
        _ = SearchAfterPauseAsync();
    }

    [RelayCommand]
    private Task AppearingAsync() => SearchNowAsync(showSpinner: Members.Count == 0);

    [RelayCommand]
    private Task RetryAsync() => SearchNowAsync(showSpinner: true);

    protected Task SearchNowAsync(bool showSpinner)
    {
        ++_searchVersion;
        return LoadPageAsync(LoadMembersAsync, showSpinner);
    }

    private async Task SearchAfterPauseAsync()
    {
        var version = ++_searchVersion;
        if (SearchDelay > TimeSpan.Zero)
        {
            await Task.Delay(SearchDelay);
        }

        // Людина друкувала далі: цей пошук уже нікому не потрібен.
        if (version == _searchVersion)
        {
            await LoadPageAsync(LoadMembersAsync, showSpinner: false);
        }
    }

    private async Task<Result> LoadMembersAsync()
    {
        var term = SearchText;
        var result = await Sender.QueryAsync<SearchMembers, IReadOnlyList<MemberSummaryDto>>(new SearchMembers(term));
        if (result.IsSuccess && term == SearchText)
        {
            Members = result.Value.Select(m => new MemberRowViewModel(m)).ToList();
            State = Members.Count == 0 ? PageState.Empty : PageState.Content;
        }

        return result;
    }
}
```

Метод `OnSearchTextChanged` — частинний метод, який генератор `CommunityToolkit.Mvvm` викликає щоразу, коли змінюється властивість `SearchText` (розділ 5.13). Захист тут дворівневий. Перший рівень — перевірка версії після паузи: якщо за 300 мс надійшла нова літера, старе очікування завершується без запиту. Другий рівень — перевірка `term == SearchText` після запиту: якщо людина продовжила друкувати вже після того, як запит пішов, відповідь на «Шев» не перезапише результатів для «Шевчук». Перший рівень економить роботу, другий гарантує коректність.

Значення 300 мс — емпіричний компроміс, а не стандарт. Менша пауза за повільного набору на телефоні знову дає запит на кожну літеру. Більша робить список помітно «запізнілим»: людина вже дописала прізвище, а результатів ще немає. Пауза оголошена властивістю, а не константою, щоб тести могли її змінювати: тест `Typing_searches_only_after_the_last_letter` встановлює 50 мс, задає три значення поспіль («О», «Ол», «Оле») і перевіряє, що диспетчер отримав рівно один запит, і саме з текстом «Оле».

Окремо пояснимо рядок `_ = SearchAfterPauseAsync();`. Символ підкреслення відкидає задачу: метод запускається, але ніхто не чекає його завершення. Так доводиться робити, бо частинний метод `OnSearchTextChanged` синхронний. Відкидати задачу безпечно лише тоді, коли метод гарантовано не викидає винятків. Інакше виняток буде загублено: він не з'явиться ні в журналі, ні на екрані. Тут ця умова виконується, бо `LoadPageAsync` перехоплює всі винятки, крім скасування, і перетворює їх на стан помилки. Правило варто сформулювати явно: **відкидати задачу можна, лише якщо всередині неї вже є обробка помилок**.

### Як це виглядає

![Рисунок 5.49 — Пошук клієнта: увесь список і відбір під час набору](figures/gym-members.png){width=4.4in}

Рисунок 5.49 показує те саме поле до і після перших літер. Одна й та сама `MemberSearchViewModel` стоїть за двома екранами: «Клієнти» і «Кого записати?». Вони різняться лише тим, що стається після дотику до рядка.

### Два записи за два дотики

Залишилася друга скарга: «натиснув двічі, вийшло два повідомлення».

> **Визначення 5.24. Повторне спрацювання** команди — повторний запуск дії, що змінює дані, до завершення першого запуску. Джерелами є подвійний дотик, дотик під час анімації переходу або нетерпляче повторне натискання, коли людина не бачить реакції.

Для читання повторний запуск лише марнує ресурси. Для зміни він небезпечний: два запити `MarkAttendance` для одного запису, два записи клієнта на одне заняття, два придбані абонементи. GymBooking захищається від цього на трьох рівнях (таблиця 5.35).


**Лістинг 5.72** — Два дотики: звичайний метод і асинхронна команда (`code/lab/Step5_Tests.cs`)

```csharp
public class DoubleTapTests
{
    [Fact]
    public async Task Async_void_handler_books_twice()
    {
        var gate = new TaskCompletionSource();
        var bookings = 0;
        async Task BookAsync() { await gate.Task; bookings++; }

        var first = BookAsync();                       // два дотики поспіль
        var second = BookAsync();
        gate.SetResult();
        await Task.WhenAll(first, second);

        bookings.ShouldBe(2);
    }

    [Fact]
    public async Task Async_command_is_off_while_it_works()
    {
        var gate = new TaskCompletionSource();
        var bookings = 0;
        var command = new AsyncRelayCommand(async () => { await gate.Task; bookings++; });

        command.Execute(null);
        command.IsRunning.ShouldBeTrue();
        command.CanExecute(null).ShouldBeFalse();      // кнопка MAUI у цей момент сіра
        if (command.CanExecute(null))
        {
            command.Execute(null);
        }

        gate.SetResult();
        await command.ExecutionTask!;

        bookings.ShouldBe(1);
        command.CanExecute(null).ShouldBeTrue();
    }
}
```

Другий із цих тестів зображено на рисунку 5.50: дотик є, а виклику немає.

![Рисунок 5.50 — Другий дотик натрапляє на вимкнену кнопку](figures/g6-19.png){width=4.8in}

| Рівень | Механізм | Що він охоплює | Чого не охоплює |
|:------|:--------------|:------------|:----------|
| Елемент керування | `AsyncRelayCommand` без паралельних виконань: `CanExecute` повертає `false`, і MAUI вимикає кнопку | Повторний дотик до тієї самої команди, зокрема в усіх рядках списку, що спільно використовують одну команду | Іншу команду на тому самому екрані |
| ViewModel | Прапорець `IsBusy` у `ViewModelBase.ExecuteAsync` | Будь-яку другу дію на екрані, поки перша не завершилася | Другий пристрій чи другий екран |
| Домен і база | Інваріанти агрегату `ClassSession` і токен конкурентності (лекції 1 і 2) | Будь-яке повторення, звідки б воно не прийшло | Нічого: це остання лінія захисту |

Таблиця 5.35 — Рівні захисту від повторного виконання дії

Перший рівень надає бібліотека. `[RelayCommand]` над асинхронним методом генерує `AsyncRelayCommand`, який, поки задача виконується, повідомляє, що не може виконатися, і генерує подію `CanExecuteChanged`. Кнопка MAUI, прив'язана до команди, підписана на цю подію і сама змінює `IsEnabled`. Важливо, що команда в рядках списку відвідувачів одна на весь екран (прив'язка через `RelativeSource` до ViewModel сторінки, розділ 4.16), тож поки триває позначення візиту для однієї людини, кнопки «Візит» вимкнені в усіх рядках.

Другий рівень охоплює різні команди на одному екрані. Адміністратор може торкнутися «Візит» для Олени, а потім одразу «Скасувати запис» для Ігоря. Це дві різні команди, і перший рівень їх не пов'язує. Тому всі дії, що змінюють дані, проходять через метод `ExecuteAsync` базового класу, який ми прочитали в лістингу 5.51.


Перевірка `if (IsBusy)` і присвоєння `IsBusy = true` не захищені замком, і це коректно. Обидва рядки виконуються в потоці інтерфейсу, а між ними немає `await`. Потік інтерфейсу обробляє події по одній, тож другий дотик не може «вклинитися» між перевіркою і присвоєнням. Якби ViewModel викликалася з кількох потоків, знадобився б `Interlocked` або `SemaphoreSlim`, але в шарі представлення такої ситуації бути не повинно. Блок `finally` гарантує, що блокування буде знято і після бізнес-помилки, і після винятку: інакше один збій назавжди «заморозив» би екран.

Третій рівень не належить шару представлення, але без нього два перші — лише зручність. Другий пристрій адміністратора, повторна доставка команди після збою чи помилка в коді ViewModel оминуть будь-який прапорець в інтерфейсі. Агрегат `ClassSession` не дозволить позначити візит удруге, а токен конкурентності з лекції 2 не дасть двом одночасним змінам мовчки перезаписати одна одну. Інтерфейс запобігає помилкам заради людини, домен — заради даних.


> **Типова помилка. Кнопка без блокування.**
>
> Обробник `async void OnBookClicked` нічого не знає про попередній дотик. На швидкому емуляторі другий дотик не встигає; на планшеті з повільним сховищем виходить два записи або помилка «клієнт уже записаний» після успішного запису.
>
> *Як виправити.* Дія, що змінює дані, — асинхронна команда без паралельних виконань. Правило в моделі лишається: воно захищає дані, команда захищає людину.

### async void і винятки

У C# асинхронний метод може повертати `Task`, `Task<T>`, `ValueTask` або `void`. Варіант `async void` існує лише заради обробників подій, сигнатура яких фіксована. Його небезпека в тому, що викликач не отримує задачі, а отже не може ні дочекатися завершення, ні перехопити виняток. Виняток з `async void` повторно викидається в контексті синхронізації, з якого метод було викликано, тобто в потоці інтерфейсу, і зупиняє застосунок.

У GymBooking є рівно одне місце, де `async void` неминучий: метод `OnAppearing` базової сторінки, який MAUI викликає щоразу, коли сторінка стає видимою (лістинг 5.73).


**Лістинг 5.73** — Базова сторінка: єдине місце з async void (`src/GymBooking.Maui/Views/ViewModelPage.cs`)

```csharp
public abstract class ViewModelPage : ContentPage, IQueryAttributable
{
    protected ViewModelPage(object viewModel) => BindingContext = viewModel;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (BindingContext is INavigationTarget target)
        {
            target.ApplyParameters(new ReadOnlyDictionary<string, object>(query));
        }
    }

    /// <remarks>
    /// Метод викликають події, тому він має бути async void. Виняток з async void нікому повернути,
    /// і він зупинив би застосунок. ViewModel сама перехоплює помилки завантаження; тут — остання лінія захисту.
    /// </remarks>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        Reload();
    }

    /// <summary>Перечитати дані екрана: він з'явився або застосунок повернувся на передній план.</summary>
    public async void Reload()
    {
        if (BindingContext is not IPageLifecycle lifecycle)
        {
            return;
        }

        try
        {
            await lifecycle.AppearingCommand.ExecuteAsync(null);
        }
        catch (Exception ex)
        {
            // Раніше тут стояв журнал, який передавала сторінка-нащадок. Жодна сторінка його
            // не передавала, тож рядок нічого не писав. Тепер журнал береться з контейнера застосунку.
            var logger = IPlatformApplication.Current?.Services
                .GetService<ILoggerFactory>()?.CreateLogger<ViewModelPage>();
            if (logger is not null)
            {
                AppLog.PageAppearingFailed(logger, ex, GetType().Name);
            }
        }
    }
}
```

ViewModel сама перетворює помилки завантаження на стан `Error` (розділ 5.14), тож у нормальній роботі блок catch не спрацьовує ніколи. Він існує на випадок помилки в самому коді ViewModel, наприклад `NullReferenceException` до виклику `LoadPageAsync`. Краще показати порожній екран і записати подію в журнал, ніж закрити застосунок посеред роботи адміністратора.


Та сама обережність потрібна з командами. Коли кнопка викликає `ICommand.Execute`, `AsyncRelayCommand` запускає задачу і за замовчуванням повторно викидає її виняток у контекст синхронізації, тобто поводиться так само, як `async void`. Бібліотека має параметр `FlowExceptionsToTaskScheduler`, який натомість передає виняток у `TaskScheduler.UnobservedTaskException`, але це лише переносить проблему туди, де її ніхто не побачить. GymBooking обирає інший шлях: методи команд не викидають винятків, бо проходять через `LoadPageAsync` або `ExecuteAsync`, які перехоплюють збої, повідомляють про них через `IErrorReporter` і показують людині зрозумілий текст.

Перезавантаження на кожну появу сторінки (а не лише при першому відкритті) — свідоме рішення. Коли адміністратор створює заняття і повертається на розклад, MAUI знову викликає `OnAppearing`, і розклад показує нове заняття без жодного повідомлення між сторінками. Альтернатива — шина повідомлень (`WeakReferenceMessenger`), через яку форма повідомляла б розклад про зміну. Вона ефективніша, але створює неявний зв'язок між ViewModels. Для локальної бази, де запит займає мілісекунди, простота перезавантаження переважує.

Останнє питання — потік, у якому виконується код після `await`. У MAUI потік інтерфейсу має власний контекст синхронізації. Якщо `await` записано без `ConfigureAwait(false)`, продовження повертається в той самий контекст, тобто в потік інтерфейсу. Це критично для ViewModel: присвоєння `Sessions = …` породжує `PropertyChanged`, прив'язка оновлює елемент керування, а елементи керування Android та iOS можна змінювати лише з потоку інтерфейсу. Тому у ViewModels GymBooking немає жодного `ConfigureAwait(false)`. У шарах застосунку та інфраструктури він допустимий, бо ці шари не торкаються інтерфейсу. У тестах контексту синхронізації немає, продовження виконуються в пулі потоків, але тести дочікуються кожної задачі, тож порядок подій залишається передбачуваним.


Таблиця 5.36 збирає всі ситуації разом.

| Ситуація | Що бачить людина без захисту | Механізм захисту | Де в коді |
|:--------|:------------|:----------|:----------|
| Швидке перемикання днів у розкладі | Заняття понеділка під виділеним «Ср» | Номер версії завантаження | `ScheduleViewModel.LoadAsync`  |
| Набір прізвища в пошуку | Шість запитів на «Шевчук», список «блимає» | Пауза після останньої літери і номер пошуку | `MemberSearchViewModel` |
| Подвійний дотик до «Візит» | Друга спроба позначити той самий візит і діалог з помилкою | `CanExecute` команди і прапорець `IsBusy` | `ViewModelBase.ExecuteAsync` |
| Повернення з форми на розклад | Щойно створеного заняття не видно | Перезавантаження на кожну появу сторінки | `ViewModelPage.OnAppearing` |
| Виняток в обробнику події сторінки | Застосунок закривається | try/catch у базовій сторінці й базовій ViewModel | `ViewModelPage`, `ViewModelBase` |
| Продовження після `await` в іншому потоці | Виняток про доступ до елемента з чужого потоку | Відсутність `ConfigureAwait(false)` у ViewModels | Усі ViewModels |

Таблиця 5.36 — Асинхронні ситуації на екранах GymBooking

Усі ці ситуації об'єднує одне: порядок подій, у якому їх задумав розробник, і порядок, у якому вони відбуваються насправді, не збігаються. Інтерфейс — це система з кількома незалежними джерелами подій (людина, база даних, операційна система, яка може поставити застосунок на паузу), і ViewModel має бути коректною за будь-якого їх чергування.


Підсумуймо. Асинхронний код у ViewModel коректний, якщо виконано чотири умови: кожна відповідь перевіряє, чи вона ще актуальна; дії, що змінюють дані, не можуть виконатися двічі; жоден виняток не залишає метод `async void` чи команду; продовження після `await` виконується в потоці інтерфейсу. Усі чотири умови перевіряються модульними тестами без запуску MAUI, і зараз ми побачимо як.

## 5.17 Форма реєстрації

Новий клієнт стоїть біля рецепції. Марина вводить номер, натискає кнопку й бачить: «Помилка BR-13». Що не так, де виправити, що ввести натомість?

### Хто перевіряє

Форма «Нове заняття» має сім полів, і кожне можна заповнити неправильно. Спокуса перевірити все у ViewModel велика: так людина бачить помилку ще до натискання «Запланувати». Але в розділі 5.12 ми домовилися, що правила живуть у ядрі. Таблиця 5.37 розкладає перевірки за рівнями, на яких вони відбуваються.


Рисунок 5.51 розкладає перевірки за рівнями, а таблиця після нього називає приклади.

![Рисунок 5.51 — Шість рівнів перевірки: від поля до бази](figures/g6-38.png){width=5.4in}

| Рівень | Що перевіряє | Хто перевіряє | Приклад |
|:--------|:------------|:------------|:--------------|
| Елемент керування  | Що взагалі можна ввести | XAML: `Keyboard`, `MaxLength`, `MinimumDate`, `Stepper.Maximum` | Клавіатура з цифрами для телефону; дата не раніше сьогодні |
| Форма | Те, чого сценарій знати не може  | ViewModel | Не обрано тренера; обраного часу немає в поясі студії |
| Value object | Формат і межі одного значення | Домен через сценарій | `SessionTitle` порожня або довша за 60 символів; неправильний номер телефону |
| Правило сценарію | Правила, яким потрібні інші дані | Обробник сценарію | Телефон уже зареєстровано (BR-13); тренер зайнятий у цей час (BR-06) |
| Інваріант агрегата | Правила стану агрегата | Агрегат | Місткість заняття не більша за місткість залу (BR-14) |
| База даних | Одночасні зміни | EF Core і SQLite | Конфлікт конкурентності (лекція 2) |

Таблиця 5.37 — Рівні перевірки введених даних у формах GymBooking

Другий рядок таблиці варто прочитати уважно. Форма перевіряє вибір тренера, бо команда `ScheduleSession` приймає Guid, а не «можливо, тренера». Перетворити «нічого не обрано» на порожній Guid і чекати, що домен відповість «тренера не знайдено», — погана ідея: повідомлення буде правдивим, але незрозумілим. Перевірка існування часу в поясі студії — окремий випадок, до якого ми дійдемо наприкінці цього розділу.

### Словник «код, поле»

Сценарій повертає одну помилку `Error` з кодом і повідомленням. Повідомлення вже сформульоване для людини, тож ViewModel має вирішити лише одне: біля якого поля його показати.


> **Визначення 5.25. Помилка поля** — пояснення, показане поруч із полем, яке його спричинило, і сформульоване так, щоб людина знала, що ввести.

> **Визначення 5.26. Відображення помилок на поля** (error-to-field mapping) — таблиця, яка ставить у відповідність коду помилки сценарію поле форми, біля якого слід показати повідомлення. Помилка з кодом, якого немає в таблиці, показується на рівні форми.


У найменшому вигляді це словник і одне розгалуження:

**Лістинг 5.74** — Код помилки обирає поле (`code/lab/Step8_FieldErrors.cs`)

```csharp
public sealed class RegisterForm
{
    private static readonly Dictionary<string, string> FieldByCode = new()
    {
        ["Membership.Name"] = "Ім'я",
        ["Membership.Phone"] = "Телефон",
        ["BR-13"] = "Телефон",
    };

    public Dictionary<string, string> FieldErrors { get; } = [];

    public string? FormError { get; private set; }

    public void Show(Error error)
    {
        if (FieldByCode.TryGetValue(error.Code, out var field))
        {
            FieldErrors[field] = error.Message;
        }
        else
        {
            FormError = error.Message;                 // нового коду не знаємо, але не мовчимо
        }
    }
}
```

**Лістинг 5.75** — Відомий код і код, якого форма ще не знає (`code/lab/Step8_FieldErrors.cs`)

```csharp
public class FieldErrorTests
{
    [Theory]
    [InlineData("Membership.Name", "Ім'я")]
    [InlineData("Membership.Phone", "Телефон")]
    [InlineData("BR-13", "Телефон")]
    public void Known_code_goes_next_to_its_field(string code, string field)
    {
        var form = new RegisterForm();

        form.Show(new Error(code, "пояснення"));

        form.FieldErrors.ShouldContainKeyAndValue(field, "пояснення");
        form.FormError.ShouldBeNull();
    }

    [Fact]
    public void Unknown_code_is_shown_above_the_button()
    {
        var form = new RegisterForm();

        form.Show(new Error("BR-99", "Правило, якого форма ще не знає."));

        form.FieldErrors.ShouldBeEmpty();
        form.FormError.ShouldBe("Правило, якого форма ще не знає.");
    }
}
```

Останній тест важливіший за перші три. Домен зміниться, форма про новий код не знатиме, і людина все одно має отримати пояснення.

Рисунок 5.52 показує весь шлях разом з обома гілками.

![Рисунок 5.52 — Шлях помилки від сценарію до поля](figures/g6-39.png){width=4.2in}

### Робимо: форма реєстрації

**Лістинг 5.76** — ViewModel реєстрації клієнта (`src/GymBooking.Presentation/ViewModels/Members/RegisterMemberViewModel.cs`)

```csharp
public sealed partial class RegisterMemberViewModel : ViewModelBase
{
    private static readonly FieldErrors ErrorFields = new(new Dictionary<string, string>
    {
        ["Membership.Name"] = nameof(Name),
        ["Membership.Phone"] = nameof(Phone),
        ["BR-13"] = nameof(Phone),
    });

    private readonly ISender _sender;
    private readonly INavigator _navigator;

    public RegisterMemberViewModel(ISender sender, INavigator navigator, IDialogService dialogs, IErrorReporter errors)
        : base(dialogs, errors)
    {
        _sender = sender;
        _navigator = navigator;
        Title = "Новий клієнт";
        State = PageState.Content;
    }

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NameError { get; set; }

    [ObservableProperty]
    public partial string Phone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? PhoneError { get; set; }

    [ObservableProperty]
    public partial string? FormError { get; set; }

    public string PhoneHint { get; } = "Будь-який запис номера: 067 123 45 67 або +38 (067) 123-45-67";

    // Щойно людина почала виправляти поле, стара помилка біля нього вже вводить в оману.
    partial void OnNameChanged(string value) => NameError = null;

    partial void OnPhoneChanged(string value) => PhoneError = null;

    [RelayCommand]
    private async Task SaveAsync()
    {
        NameError = PhoneError = FormError = null;
        Guid memberId = default;
        var saved = await ExecuteAsync(
            async () =>
            {
                var result = await _sender.SendAsync<RegisterMember, MemberId>(new RegisterMember(Name, Phone));
                memberId = result.IsSuccess ? result.Value.Value : default;
                return result;
            },
            ShowErrorAsync);
        if (!saved)
        {
            return;
        }

        await Dialogs.ToastAsync($"Клієнта {Name.Trim()} зареєстровано");

        // «..» прибирає форму зі стека: кнопка «Назад» з картки клієнта поведе до списку, а не до порожньої форми.
        await _navigator.GoToAsync("../" + Routes.MemberDetails, new Dictionary<string, object>
        {
            [Routes.MemberIdParameter] = memberId,
        });
    }

    private Task ShowErrorAsync(Error error)
    {
        switch (ErrorFields.FieldFor(error))
        {
            case nameof(Name): NameError = error.Message; break;
            case nameof(Phone): PhoneError = error.Message; break;
            default: FormError = error.Message; break;
        }

        return Task.CompletedTask;
    }
}
```

У застосунку словник живе в окремому класі, бо він потрібен трьом формам:

**Лістинг 5.77** — Клас FieldErrors: увесь перекладач із коду на поле (`src/GymBooking.Presentation/Forms/FieldErrors.cs`)

```csharp
public sealed class FieldErrors(IReadOnlyDictionary<string, string> fieldByCode)
{
    public const string Form = "";

    public string FieldFor(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return fieldByCode.TryGetValue(error.Code, out var field) ? field : Form;
    }
}
```

Форма нового заняття влаштована так само, як форма реєстрації, лише полів більше:

**Лістинг 5.78** — Таблиця помилок форми «Нове заняття» (`src/GymBooking.Presentation/ViewModels/Schedule/NewSessionViewModel.cs`)

```csharp
private static readonly FieldErrors ErrorFields = new(new Dictionary<string, string>
{
    ["Scheduling.Title"] = nameof(SessionTitle),
    ["Scheduling.TrainerInactive"] = nameof(SelectedTrainer),
    ["Scheduling.StartInPast"] = nameof(Date),
    ["Scheduling.Duration"] = nameof(SelectedDuration),
    ["BR-14"] = nameof(Capacity),
});
```

Таблиця каже, *де* показати; сам показ — це одне розгалуження:

**Лістинг 5.79** — Помилка стає біля свого поля або в банері форми (`src/GymBooking.Presentation/ViewModels/Schedule/NewSessionViewModel.cs`)

```csharp
private Task ShowErrorAsync(Error error)
{
    switch (ErrorFields.FieldFor(error))
    {
        case nameof(SessionTitle): SessionTitleError = error.Message; break;
        case nameof(SelectedTrainer): SelectedTrainerError = error.Message; break;
        case nameof(Date): DateError = error.Message; break;
        case nameof(SelectedDuration): SelectedDurationError = error.Message; break;
        case nameof(Capacity): CapacityError = error.Message; break;
        default: FormError = error.Message; break;
    }

    return Task.CompletedTask;
}
```

Ключ до надійності — гілка `default`. Помилка накладки в розкладі (BR-06) не стосується одного поля: її можна виправити зміною тренера, залу, дати чи часу. Тому вона потрапляє в банер над кнопкою. Туди ж потрапить будь-яка помилка, яку домен навчиться повертати в майбутньому. Форма ніколи не «проковтне» помилку мовчки, навіть якщо таблицю відображення не оновили.

Властивість `CapacityError` і решта властивостей помилок мають тип `string?`: `null` означає «помилки немає». Цього достатньо для XAML. Елемент `FormField` показує текст помилки під полем, фарбує рамку і змінює підказку для читача екрана, щойно властивість стає непорожньою.

Таблиця 5.38 зводить коди помилок, які форми GymBooking ставлять біля полів.


| Форма | Код помилки | Поле | Звідки помилка |
|:------|:----------|:------|:------------|
| Нове заняття | `Scheduling.Title` | Назва | Value object `SessionTitle` |
| Нове заняття | `Scheduling.TrainerInactive` | Тренер | Сценарій `ScheduleSession` |
| Нове заняття | `Scheduling.StartInPast` | Дата | Агрегат `ClassSession` |
| Нове заняття | `Scheduling.Duration` | Тривалість  | Value object `TimeSlot` |
| Нове заняття | BR-14 | Місткість | Агрегат `ClassSession` |
| Нове заняття | BR-06 | банер форми | Доменна служба `ScheduleConflictChecker` |
| Новий клієнт | `Membership.Name` | Ім'я | Value object `PersonName` |
| Новий клієнт | `Membership.Phone`, BR-13 | Телефон | `PhoneNumber`; сценарій `RegisterMember` |
| Новий абонемент | BR-10 | банер форми | Сценарій `PurchaseMembership` |

Таблиця 5.38 — Коди помилок сценаріїв і поля форм

Коди помилок стали частиною контракту між ядром і інтерфейсом. Якщо хтось перейменує BR-13 на `Membership.PhoneTaken`, помилка не зникне, але переїде з-під поля телефону в банер. Це не катастрофа, проте тести форм (розділ 5.16) ловлять і її: тест реєстрації з зайнятим телефоном перевіряє, що повідомлення стоїть саме у властивості `PhoneError`.

### Форма на екрані

![Рисунок 5.53 — Форма реєстрації: порожня і після спроби зберегти](figures/gym-form.png){width=4.4in}

Правий бік рисунка 5.53 складається з трьох речей, які ми щойно написали: текст під полем, рамка й перше хибне поле, до якого форма прокрутилася.

### Усі помилки разом

Порожня форма має не одну помилку, а три: не обрано тренера, не обрано зал, немає часу. Якщо показувати їх по одній, людина тричі натисне «Запланувати» і тричі отримає відмову. У лекції 1 ми відклали це питання до екрана, і тут його місце.

Модель зупиняється на першому порушенні, і це правильно: `SessionTitle.Create` не знає, що десь поруч є ще й тренер. Збирати всі зауваження може лише той, хто бачить форму цілком. Фаулер описав для цього шаблон *Notification*: перевірки не повертають першу помилку, а записують кожну у спільний список.

**Лістинг 5.80** — Список зауважень до форми (`code/lab/Step8_AllAtOnce.cs`)

```csharp
public sealed class Notes
{
    private readonly Dictionary<string, string> _byField = [];

    public IReadOnlyDictionary<string, string> ByField => _byField;

    public bool IsClean => _byField.Count == 0;

    /// <summary>Перше зауваження до поля лишається: людині досить однієї причини за раз.</summary>
    public void Require(bool condition, string field, string message)
    {
        if (!condition)
        {
            _byField.TryAdd(field, message);
        }
    }
}
```

**Лістинг 5.81** — Три перевірки, жодна не зупиняє іншу (`code/lab/Step8_AllAtOnce.cs`)

```csharp
public static class NewSessionCheck
{
    public static Notes Check(string? trainer, string? hall, TimeSpan? start)
    {
        var notes = new Notes();
        notes.Require(trainer is not null, "Тренер", "Оберіть тренера.");
        notes.Require(hall is not null, "Зал", "Оберіть зал.");
        notes.Require(start is not null, "Час", "Вкажіть час початку.");
        return notes;
    }
}
```

Метод `Require` записує зауваження, але не перериває роботи: ні `return`, ні винятку в ньому немає. `TryAdd` лишає перше зауваження до поля, бо дві фрази під одним полем людина не читає. Форма «Нове заняття» робить те саме без окремого класу: метод `SaveAsync` спершу заповнює `SelectedTrainerError`, `SelectedHallError` і `DateError`, а вже тоді вирішує, чи надсилати команду.

Межа проходить там само, де й раніше. Форма збирає лише те, що знає сама: чи поле заповнене, чи існує такий час. Правила ядра вона не повторює, тому їхні порушення приходять по одному, у відповіді сценарію. Є й проміжний випадок: валідатор із лекції 3 з'єднує кілька повідомлень в одну помилку з кодом `Validation`. Один текст про кілька речей не можна поставити під одне поле, тож у таблиці форми цього коду немає, і він потрапляє в банер.

> **Поясніть своїми словами.** Чому клас `Notes` доречний у формі, але був би шкідливим усередині `ClassSession.Book`?

### Коли прибирати помилку

Помилка біля поля корисна, поки вона правдива. Щойно людина почала редагувати телефон, повідомлення «Клієнт з таким телефоном уже зареєстрований» може вже не стосуватися того, що введено. Тому `RegisterMemberViewModel` прибирає помилку поля в точці розширення `OnPhoneChanged` (лістинг 5.76). Решту помилок форма очищає на початку кожного збереження, у методі `ClearErrors`. Обидва правила разом дають просту поведінку: помилка видима з моменту відповіді сценарію до першої зміни поля або до наступної спроби.

Протилежна стратегія, перевірка під час введення кожного символу, для мобільної форми здебільшого шкодить. Людина ще не дописала номер, а під полем уже червоніє «Неправильний номер». Дослідження зручності форм рекомендують показувати помилку після того, як людина залишила поле або спробувала надіслати форму [4]. GymBooking обирає другий варіант, бо він не потребує перевірок у ViewModel.

### Час, якого не існує

Одну перевірку форма мусить робити сама, бо домен про неї не дізнається.

Форма нового заняття має дві окремі властивості, `Date` і `Time`, бо так працюють елементи `DatePicker` і `TimePicker`. Їх треба поєднати в момент початку заняття типу `DateTimeOffset`, і цей момент залежить від часового поясу студії. У поясі Києва останньої неділі березня о 03:00 годинник переводять на 04:00, тож 28 березня 2027 року моменту «03:30 за київським часом» не існує взагалі. Останньої неділі жовтня навпаки: година з 03:00 до 04:00 повторюється двічі.

> **Визначення 5.27. Недійсний місцевий час** (invalid local time) — значення дати й часу, яке не відповідає жодному моменту в заданому часовому поясі, бо потрапляє в розрив під час переходу на літній час. *Неоднозначний місцевий час* (ambiguous local time) — значення, якому відповідають два моменти, бо воно потрапляє в повторену годину під час переходу на зимовий час.


Обидва випадки показано на рисунку 5.54.

![Рисунок 5.54 — Дві особливі ночі року](figures/g6-41.png){width=5.6in}

Клас `TimeZoneInfo` має методи `IsInvalidTime` і `IsAmbiguousTime` саме для цих випадків. Лістинг 5.82 показує, як форма будує момент початку і що робить із недійсним часом.


**Лістинг 5.82** — Дата й час форми стають моментом у поясі студії (`src/GymBooking.Presentation/ViewModels/Schedule/NewSessionViewModel.cs`)

```csharp
private DateTimeOffset? StartInStudioTime()
{
    var local = DateTime.SpecifyKind(Date.Date + Time, DateTimeKind.Unspecified);
    var zone = _time.LocalTimeZone;
    return zone.IsInvalidTime(local) ? null : new DateTimeOffset(local, zone.GetUtcOffset(local));
}
```

Часовий пояс береться з `TimeProvider.LocalTimeZone`, а не з `TimeZoneInfo.Local`. Пояс телефону може не збігатися з поясом студії: адміністратор у відрядженні відкриває розклад Чернівців з телефону, налаштованого на час Варшави. `StudioTimeProvider` перевизначає `LocalTimeZone` поясом студії, і вся логіка дат у Presentation працює в ньому незалежно від налаштувань пристрою.

Неоднозначний час форма не відхиляє. Для нього `GetUtcOffset` повертає зміщення стандартного (зимового) часу, тобто заняття «о 03:30» 31 жовтня 2027 року почнеться в другій із двох таких годин. Для студії, що не працює вночі, це прийнятне правило, і ми лише фіксуємо його тестом. Якби студія працювала цілодобово, форма мала б запитати, яку з двох годин мають на увазі; це вправа 6 наприкінці частини.

Чи не простіше перевіряти такий час у домені? Ні, бо домен отримує вже готовий `DateTimeOffset`, у якому розриву немає: будь-який момент часу існує. Недійсним буває лише *місцеве* значення, яке ввела людина, а перетворення місцевого значення на момент відбувається саме у формі. Перевірка живе там, де виникає проблема.

### Слова

Текст — частина інтерфейсу, а не підпис до нього. У GymBooking до нього застосовано такі правила:

1.  **Кнопка називає дію дієсловом.** «Запланувати», «Записати клієнта», «Оформити» на сторінці нового абонемента, а не «ОК» чи «Зберегти». Людина, яка бачить лише кнопку, знає, що станеться після дотику.

2.  **Повідомлення про помилку каже, що сталося і що робити.** «Зал у цей час зайнятий іншим заняттям» дає підказку для виправлення; «Помилка BR-06» — ні.

3.  **Текст не залежить від статі людини.** Застосунок не знає статі клієнта і не повинен її вгадувати за ім'ям. Тому кнопки називаються «Візит» і «Неявка», а не «Прийшов» і «Не прийшов», а спливне повідомлення каже «Запис підтверджено: Олена Шевчук», а не «Олена Шевчук записаний». Так само сформульовано статуси в списку учасників: «Записано», «Візит відмічено», «Неявка», а не «Записаний» чи «Не прийшов».

4.  **Числівники узгоджуються з числом.** «1 місце», «3 місця», «12 місць», «21 місце». У українській мові форма іменника залежить від останніх цифр числа, і функція `StudioFormat.Plural` визначає її за правилом: 1 (крім 11) — перша форма; 2–4 (крім 12–14) — друга; усе інше — третя. Текст «Місць: 3» чи «3 місця(ь)» негайно видає недбалий переклад.

5.  **Час і дати — у форматі студії.** 24-годинний формат, назви днів і місяців українською в правильному відмінку («середа, 3 лютого»).

6.  **Порожній стан підказує наступний крок.** «На цей день занять не заплановано» супроводжується кнопкою «Запланувати заняття», а порожній результат пошуку повторює те, що шукали: «Нікого не знайдено за запитом «Зенон»».


Таблиця 5.39 порівнює типові тексти першої версії інтерфейсу з тими, що залишилися після редагування.


| Місце | До | Після | Що змінилося |
|:--------|:----------|:------------|:------------|
| Кнопка форми заняття | «Зберегти» | «Запланувати» | Названо дію предметної області |
| Кнопки відмітки | «Прийшов» / «Не прийшов» | «Візит» / «Неявка» | Нейтральні щодо статі; коротші |
| Попередження про скасування | «До заняття менше 12 годин» | «Настав час пізнього скасування…» | Текст більше не дублює число з домену, яке до того ж було хибним |
| Запис на повне заняття | «Успішно» | «Місць немає: Марта Бойко у листі очікування, позиція 2» | Людина дізнається про результат, який відрізняється від очікуваного |
| Непередбачена помилка | Текст винятку | «Дію не виконано через технічну помилку. Спробуйте ще раз…» | Технічні деталі — у журнал; людині — що робити |

Таблиця 5.39 — Тексти інтерфейсу: до і після редагування

Третій рядок таблиці варто запам'ятати окремо. Перша версія попередження містила число «12 годин», а домен (лекція 1) визначає вікно пізнього скасування в дві години. Текст інтерфейсу дублював бізнес-правило і розійшовся з ним. Згодом знайшлося й друге таке місце: діалог підтвердження писав «до початку менше двох годин». Число там було правильним, але все одно дублювало правило і розійшлося б з ним після першої ж зміни правил, тож його теж прибрано. Виправлена версія не називає числа: вона каже лише, що час пізнього скасування настав, а те, чи він настав, вирішує домен (прапорець `CancellationWouldBeLate` у DTO). Це той самий принцип єдиного джерела правди, що й у розділі 5.17: інтерфейс не повинен знати чисел з бізнес-правил, бо вони змінюються незалежно від нього.


> **Типова помилка. Показати код правила замість пояснення.**
>
> Код потрапляє в текст найчастіше через діалог, де повідомлення складали руками. У застосунку курсу є такий рядок: діалог скасування заняття каже «Усі записи буде скасовано без списання візитів (BR-11)». Знайдіть його в `SessionDetailsViewModel` і виправте; вправа 8 просить тест, який не пропустить наступного.
>
> *Як виправити.* Код лишається в `Error.Code` для програми, журналу й тестів. Людина бачить лише `Message`.

<!-- -->

> **Типова помилка. Помилка лише кольором.**
>
> Червона рамка без тексту нічого не каже людині, яка не розрізняє червоного, і тій, яка слухає екран. Та й решті вона каже лише «погано», без «що робити».
>
> *Як виправити.* Рамка, текст під полем і підказка для читача екрана. `FormField` робить усе три зміни в одному методі, тому забути одну з них неможливо.

<!-- -->

> **Поясніть своїми словами.** Чому форма не викликає `PhoneNumber.Create`, щоб показати помилку ще до натискання «Зареєструвати»? Що сталося б, якби завтра студія дозволила закордонні номери?

**Що маєте побачити.** Зареєструйте клієнта з телефоном, який уже є в базі. Під полем «Телефон» з'явиться «Клієнт з таким телефоном уже зареєстрований», рамка потовщає, а щойно ви змините цифру, помилка зникне.

**Підсумок.** Ядро каже, яке правило порушено, форма знає, біля якого поля це показати, компонент знає, як це виглядає. Третю скаргу знято. Лишилося перевірити, чи все це видно й чи можна в це влучити.

## 5.18 Тести екранів

Екрани працюють. Щоб переконатися, ми весь час натискали кнопки руками. Ще раз після кожної зміни? Для дванадцяти екранів? Нехай це робить хтось швидший.

### Як ми це перевіряємо

Головна практична користь MVVM полягає не в тому, що код розкладено по різних файлах, а в тому, що поведінку екрана можна перевірити без екрана. ViewModel не знає про сторінки, кнопки й платформи (розділ 5.12), отже тест може створити її як звичайний об'єкт, підставити замість диспетчера, діалогів і навігації керовані замінники, виконати команду і перевірити, що змінилося. Такий тест не запускає емулятор, не створює базу даних і виконується за мілісекунди. У GymBooking 69 тестів шару представлення проходять швидше, ніж відкривається емулятор Android.


> **Нагадування, розділ 5.10.** *Тестовий двійник* (test double) — об'єкт, який під час тесту заміняє справжню залежність тестованого коду і поводиться так, як потрібно тесту [5]. Залежно від ролі розрізняють заглушку-пустушку (dummy), що лише заповнює параметр; заглушку (stub), що повертає заздалегідь задані відповіді; шпигуна (spy), що запам'ятовує виклики для подальшої перевірки; макет (mock), що сам перевіряє очікувані виклики; і підробку (fake) — спрощену, але робочу реалізацію.


У тестах ViewModels GymBooking використано п'ять двійників (таблиця 5.40). Жоден із них не створено бібліотекою макетів на кшталт Moq чи NSubstitute: кожен — короткий клас, написаний вручну. Для інтерфейсів із кількома методами це не важче за налаштування макета, зате тест читається як звичайний код, а повідомлення про помилку вказує на конкретний рядок.


| Двійник | Що заміняє | Роль за Месарошем | Що вміє |
|:--------|:----------|:--------|:--------------|
| `FakeSender` | `ISender` (диспетчер сценаріїв) | Заглушка і шпигун | Відповідає на кожен тип повідомлення заданою функцією; запам'ятовує всі надіслані повідомлення |
| `FakeDialogs` | `IDialogService` | Шпигун із заданими відповідями | Збирає діалоги, підтвердження і спливні повідомлення; повертає задану відповідь на запитання |
| `FakeNavigator` | `INavigator` | Шпигун | Записує маршрути, параметри і кількість повернень назад |
| `FakeErrorReporter` | `IErrorReporter` | Шпигун | Збирає винятки, про які повідомила ViewModel |
| `StudioClock` | `TimeProvider` | Підробка | Фіксований момент часу і київські правила переходу на літній час |

Таблиця 5.40 — Тестові двійники в `Presentation.Tests`

Найважливіший із них — `FakeSender`. Він є водночас заглушкою (тест каже, що відповісти на запит) і шпигуном (після дії тест перевіряє, які команди пішли до сценаріїв). Якщо ViewModel надішле повідомлення, на яке тест не задав відповіді, двійник кидає виняток із назвою типу. Це свідомий вибір: мовчазна відповідь за замовчуванням ховала б помилки, коли ViewModel несподівано звертається до сценарію, про який тест не знає (лістинг 5.83).


**Лістинг 5.83** — Диспетчер, якому тест каже, що відповісти (`tests/GymBooking.Presentation.Tests/Fakes/FakeSender.cs`)

```csharp
public sealed class FakeSender : ISender
{
    private readonly Dictionary<Type, Func<object, Task<object>>> _answers = [];

    public List<object> Sent { get; } = [];

    public FakeSender On<TMessage>(Func<TMessage, Result> answer) => OnAsync<TMessage>(m => Task.FromResult<object>(answer(m)));

    public FakeSender On<TMessage, TResult>(Func<TMessage, Result<TResult>> answer) =>
        OnAsync<TMessage>(m => Task.FromResult<object>(answer(m)));

    public FakeSender OnAsync<TMessage>(Func<TMessage, Task<object>> answer)
    {
        _answers[typeof(TMessage)] = m => answer((TMessage)m);
        return this;
    }

    public FakeSender Throws<TMessage>(Exception exception) =>
        OnAsync<TMessage>(_ => Task.FromException<object>(exception));

    public IEnumerable<T> SentOf<T>() => Sent.OfType<T>();

    public async Task<Result> SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand => (Result)await AnswerAsync(command!);

    public async Task<Result<TResult>> SendAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand<TResult> => (Result<TResult>)await AnswerAsync(command!);

    public async Task<Result<TResult>> QueryAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
        where TQuery : IQuery<TResult> => (Result<TResult>)await AnswerAsync(query!);

    private Task<object> AnswerAsync(object message)
    {
        Sent.Add(message);
        return _answers.TryGetValue(message.GetType(), out var answer)
            ? answer(message)
            : throw new InvalidOperationException($"Тест не сказав, що відповісти на {message.GetType().Name}.");
    }
}
```

Усі двійники зібрано в невеликий клас `Ui`, який тест створює одним рядком. Він дає доступ до диспетчера, діалогів, навігації, звіту про помилки і годинника. Так кожен тест починається однаково, а налаштування стосується лише того, що в цьому тесті особливе.


Кожен тест ViewModel має три частини: підготовку (налаштування відповідей двійників), дію (виконання команди) і перевірку (огляд того, що змінилося). Цю схему називають Arrange–Act–Assert. Назва тесту — повне речення англійською мовою, що описує поведінку з погляду людини: `Successful_action_is_confirmed_with_a_toast_and_the_session_is_reloaded`. Коли тест падає, назва в звіті CI одразу каже, яка обіцянка екрана порушена (лістинг 5.84).


**Лістинг 5.84** — Тест дії на екрані заняття (`tests/GymBooking.Presentation.Tests/SessionDetailsViewModelTests.cs`)

```csharp
public async Task Successful_action_is_confirmed_with_a_toast_and_the_session_is_reloaded()
{
    var ui = new Ui();
    var vm = await OpenAsync(ui, Details());
    ui.Sender.On<CancelBooking>(_ => Result.Success());

    await vm.CancelBookingCommand.ExecuteAsync(vm.Bookings[0]);

    ui.Sender.SentOf<CancelBooking>().ShouldHaveSingleItem().ShouldBe(new CancelBooking(SessionId, OlenaId));
    ui.Dialogs.Toasts.ShouldHaveSingleItem().ShouldBe("Запис клієнта Олена Шевчук скасовано");
    ui.Sender.SentOf<GetSessionDetails>().Count().ShouldBe(2);
}
```

Зверніть увагу, що тест виконує команду так само, як її виконала б кнопка: через `CancelBookingCommand.ExecuteAsync`, а не через приватний метод `CancelBookingAsync`. Тест перевіряє лише те, що можна спостерігати ззовні: властивості, до яких прив'язана сторінка, команди, що пішли до сценаріїв, діалоги й переходи. Він нічого не знає про поля `_loadVersion` чи `_sessionId`. Завдяки цьому внутрішню реалізацію можна змінювати, не переписуючи тестів, поки поведінка залишається тією самою.

Другий принцип — перевіряти точний текст, який побачить людина, там, де він є частиною вимоги. Повідомлення «Запис клієнта Олена Шевчук скасовано» — не деталь реалізації, а результат роботи над текстами інтерфейсу (розділ 4.20). Якщо хтось змінить його на «Операцію виконано успішно», тест упаде, і це правильно: зміна погіршує інтерфейс і має бути свідомим рішенням, а не побічним ефектом.


| Клас тестів | Методів | Що перевіряють |
|:----------|:---|:-------------|
| `StartupViewModelTests` | 3 | перехід до розкладу після підготовки; пояснення і повтор, якщо базу не відкрито |
| `ScheduleViewModelTests` | 8 | час студії на картках, вільні місця, плашка повного заняття, порожній день, помилка запиту, застаріла відповідь, перехід до заняття, назва дня для читача |
| `SessionDetailsViewModelTests` | 9 | доступні дії залежно від стану заняття, попередження про пізнє скасування, підтвердження, бізнес-помилка, конфлікт версій, непередбачений виняток, відсутнє заняття |
| `FormViewModelTests` | 17 | помилки біля полів, обмеження місткості залом, час студії, пропущена весною година, порожня студія, зайнятий телефон, перехід до картки після реєстрації, перетин абонементів, позиція в листі очікування |
| `MemberSearchTests` і `FormattingTests` | 4 | пауза під час набору, порожній результат, числівники, телефон |
| `StudioViewModelTests` | 11 | вкладка «Студія»: тренери, зали, підказка першого запуску |

Таблиця 5.41 — Тести екранів GymBooking

Методів 52, а тестів 69 (у готовому репозиторії їх 73: чотири про вхід додасть лекція 6): параметризовані методи (`[Theory]`) виконуються окремо для кожного набору даних. Наприклад, `Use_case_errors_appear_next_to_their_fields` для кожного коду помилки сценарію перевіряє, що повідомлення стало біля свого поля, а не в загальному банері (розділ 5.17).

Тести, що залежать від поточного часу, — одне з найчастіших джерел нестабільності. Тест, який перевіряє попередження про пізнє скасування, пройде вдень і впаде о пів на першу ночі, якщо він порівнює час заняття з `DateTime.Now`. Тому ViewModels GymBooking отримують годинник через абстракцію `TimeProvider` (лекція 3), а тести підставляють `StudioClock` — годинник, зупинений у понеділок, 1 лютого 2027 року, о 09:00 за часом студії.

Підробка має ще одну функцію: власні правила часового поясу. Вона не звертається до системної бази поясів, а створює пояс із київськими правилами переходу — на літній час в останню неділю березня о 03:00 і назад в останню неділю жовтня о 04:00. Причина практична: контейнер CI може не мати бази часових поясів, а на Windows ідентифікатор поясу інший, ніж на Linux. Тест, який залежить від середовища, перевіряє середовище, а не код. Саме цей годинник дозволяє тесту `Time_skipped_by_the_spring_clock_change_is_rejected_by_the_form` переконатися, що форма відхиляє 28 березня 2027 року о 03:30 — момент, якого в Києві не існує.


Модульні тести не бачать трьох речей: XAML, платформних адаптерів і того, як інтерфейс сприймає людина. Їх закривають інші рівні перевірки (рисунок 5.55).


![Рисунок 5.55 — Рівні перевірки: чим вище, тим швидше](figures/g6-20.png){width=6.2in}

Про XAML піклується компілятор: завдяки атрибутам `x:DataType` прив'язки компілюються (розділ 4.16), тож про помилку в назві властивості ViewModel релізне збирання каже попередженням, а не порожнім полем на екрані. Межу між шарами охороняють архітектурні тести, описані в розділі 5.12: множину заборонених типів домену обчислює відбиття, а `NetArchTest` перевіряє, що жоден тип Presentation на них не посилається. Контраст кольорів перевіряє скрипт у CI (розділ 4.20). Ручна перевірка на пристрої — останній і найдорожчий рівень, тому на нього залишають лише те, що не можна перевірити автоматично: зручність жестів, роботу з TalkBack, вигляд у темній темі й на маленькому екрані. Список таких перевірок наведено в розділі 4.20.

Засада всієї піраміди проста: кожну помилку варто ловити на найвищому рівні, де її можна помітити. Помилку в обчисленні вільних місць дешевше знайти тестом ViewModel за мілісекунду, ніж побачити на телефоні після п'ятихвилинної збірки.


**Що маєте побачити.** Замініть у `VersionedDayScreen` перевірку на `if (true)`. Впаде один тест, і в повідомленні стоятиме «заняття вівторка». Саме таке повідомлення варто мати замість дзвінка від адміністратора.

**Підсумок.** Порядок запитань належить людині, порядок відповідей не належить нікому. Екран показує лише відповідь на останнє запитання, пошук чекає на паузу, а дія, що змінює дані, не виконується двічі. Усе це перевірено без телефона.

### Тест, який записує розмову

Повернімося до скасування з розділу 5.13. У ньому є запитання людині, отже, є дві гілки, і тест потрібен обом. Відмову забувають найчастіше.

**Лістинг 5.85** — Людина передумала, і нічого не сталося (`tests/GymBooking.Presentation.Tests/SessionDetailsViewModelTests.cs`)

```csharp
public async Task Late_cancellation_warns_that_a_visit_will_be_consumed_and_refusal_sends_nothing()
{
    var ui = new Ui();
    var vm = await OpenAsync(ui, Details(late: true));
    ui.Dialogs.ConfirmAnswer = false;

    await vm.CancelBookingCommand.ExecuteAsync(vm.Bookings[0]);

    ui.Dialogs.Confirmations.ShouldHaveSingleItem().Message.ShouldContain("спишеться візит");
    ui.Sender.SentOf<CancelBooking>().ShouldBeEmpty();
}
```

Подивіться на останню перевірку: до ядра *не* пішло жодної команди. Без неї тест пройшов би й тоді, коли діалог показали вже після скасування.

### Хай контейнер перевіряє себе

Другий тест у файлі `Step4_Lifetimes.cs` вмикає перевірку контейнера, і той відмовляється створювати сервіс `Singleton`, який захопив контекст. У лекції 3 ми познайомилися з цими параметрами, тепер вони стережуть увесь застосунок.

> **Визначення 5.28. Корінь композиції** (composition root) — єдине місце в застосунку, де модулі з'єднуються між собою: реєструються реалізації інтерфейсів і визначаються часи життя об'єктів [7]. Решта коду отримує залежності через конструктори і не знає, як їх створено.

У GymBooking корінь композиції — метод `CreateMauiApp` у класі `MauiProgram`. Він викликає `AddApplication`, `AddInfrastructure` і `AddPresentation`, додає адаптери MAUI для навігації й діалогів та реєструє сторінки. Помилка тут проявляється пізно і болісно: якщо забути зареєструвати одну залежність, застосунок успішно зберетися і стартує, але впаде в ту мить, коли людина вперше відкриє екран, якому ця залежність потрібна. На демонстрації це може бути третій екран, на який ніхто не заходив під час розробки.

Контейнер `Microsoft.Extensions.DependencyInjection` має два параметри, які переносять цю помилку на момент побудови (таблиця 5.42).


| Параметр | Що перевіряє | Яку помилку знаходить у GymBooking |
|:------|:--------------|:----------------|
| `ValidateOnBuild` | Що для кожної зареєстрованої служби можна побудувати всі залежності конструктора | Забута реєстрація сценарію, репозиторію чи порту інтерфейсу |
| `ValidateScopes`  | Що служби з часом життя `Scoped` не отримуються з кореневого контейнера і не потрапляють у `Singleton` | Захоплену залежність (captive dependency): `DbContext` усередині сервісу `Singleton`, який жив би весь час роботи застосунку |

Таблиця 5.42 — Параметри перевірки контейнера DI

MAUI-проєкт неможливо зібрати й запустити в звичайному тестовому середовищі, тому тест кореня композиції будує контейнер з усіх реєстрацій, окрім платформних, а порти інтерфейсу заміняє пустушками (лістинг 5.86). Тест живе в проєкті `Infrastructure.Tests`, бо використовує справжню SQLite у пам'яті.


**Лістинг 5.86** — Перевірка кореня композиції без телефона (`tests/GymBooking.Infrastructure.Tests/CompositionTests.cs`)

```csharp
public void Every_view_model_resolves_from_the_real_container(Type viewModel)
{
    using var provider = BuildProvider();

    provider.GetRequiredService(viewModel).ShouldNotBeNull();
}

[Fact]
public void View_models_are_transient_so_screens_do_not_share_state()
{
    using var provider = BuildProvider();

    provider.GetRequiredService<ScheduleViewModel>()
        .ShouldNotBeSameAs(provider.GetRequiredService<ScheduleViewModel>());
}

private static ServiceProvider BuildProvider()
{
    var services = new ServiceCollection();
    services.AddLogging();
    services.AddApplication().AddInfrastructure("Data Source=:memory:").AddPresentation();
    services.AddSingleton<INavigator, NullUi>();
    services.AddSingleton<IDialogService, NullUi>();
    services.AddSingleton<IErrorReporter, NullUi>();
    services.AddSingleton<IAppInitializer, NullUi>();
    services.AddSingleton<IAppVersion, NullUi>();
    services.AddSingleton<IDiagnostics, NullUi>();
    return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
```

Ще один тест у тому самому класі перевіряє, що ViewModels мають тимчасовий час життя: два запити до контейнера повертають два різні об'єкти. Якби ViewModel розкладу випадково зареєстрували як `Singleton`, два вікна чи дві вкладки ділили б один стан, а вибраний день на одній з'являвся б на іншій.

Поруч живуть тести демонстраційних даних (`DemoStudioSeederTests`). Вони перевіряють, що порожня студія отримує тиждень занять, серед яких є повне заняття з листом очікування, і що повторний запуск нічого не дублює. Ці дані проходять ті самі сценарії, що й дії з екранів, тож якщо правило домену зміниться, тест покаже, що застосунок більше не стартує з наповненим розкладом.


> **Типова помилка. Контекст бази як Singleton.**
>
> Його реєструють як `Singleton`, щоб «не створювати щоразу». Симптоми з'являються згодом: екран показує старі місця, після помилки збереження ламаються всі наступні, а два одночасні запити кидають виняток про другу операцію на тому самому контексті.
>
> *Як виправити.* Контекст живе одну операцію. Створити його дешево, тримати дорого.

**Підсумок.** `await` не переносить роботу, а лише не заважає чекати. SQLite працює там, звідки її покликали, тож кличемо її з фонового потоку. Кожна операція має власний контекст, а контейнер перевіряє це під час збирання. Екран вільний, і людина цим користується: натискає далі, не чекаючи відповіді.

### Довідник: симптом, причина, рішення

У попередніх розділах кожну проблему розглянуто поруч із рішенням. Тут вони зібрані разом як довідник: за симптомом можна знайти причину і розділ, де пояснено рішення. Таблиця 5.43 містить проблеми, які трапляються в навчальних проєктах найчастіше, а позначка «знайдено» вказує на ті, що були в самому GymBooking і вже виправлені.


| № | Симптом | Причина | Рішення | Розділ |
|:----|:------------|:------------|:------------|:------|
| 1 | Екран показує дані іншого дня, ніж виділено | Відповіді асинхронних запитів приходять не в тому порядку, у якому їх надіслано | Лічильник версій; застаріла відповідь ігнорується | 5.16 |
| 2 | Подвійне натискання створює два записи | Команда дозволяє паралельне виконання | `AsyncRelayCommand` за замовчуванням вимикає кнопку на час виконання; `ExecuteAsync` із прапорцем `IsBusy` | 5.14, 5.16 |
| 3 | Пошук надсилає запит на кожну літеру | Немає паузи між введенням і запитом | Затримка 300 мс і перевірка, що текст не змінився | 5.16 |
| 4 | Після перемикання на темну тему частина кольорів лишається світлою | Конвертер повертає `Color`, обчислений один раз | Конвертер повертає стиль з `AppThemeBinding` | 4.16, 4.20 |
| 5 | Застосунок падає без повідомлення під час відкриття сторінки | Виняток в `async void` `OnAppearing` | `try` і `catch` у базовій сторінці та стан `Error` | 5.16, 5.14 |
| 6 | Відкрита картка показує попереднього клієнта | ViewModel зареєстрована як `Singleton` і зберігає стан | Сторінки й ViewModel — `Transient`; тести кореня композиції | 5.11 |
| 7 | Список дуже повільний і «стрибає» при прокручуванні | `CollectionView` усередині `ScrollView` втрачає віртуалізацію | `CollectionView` на всю висоту або `BindableLayout` для коротких списків | 4.16 |
| 8 | Подвійна межа поля на Android | Нативне підкреслення поверх рамки `FormField` | Mapper обробника, прозорий відтінок фону | 4.16 |
| 9 | Після «Назад» людина повертається до вже заповненої форми | Перехід уперед додає форму до стека | Відносний маршрут `../member` замінює форму | 5.15 |
| 10  | За великого шрифту текст обрізаний (знайдено) | Фіксовані `HeightRequest`, `WidthRequest` | Мінімальні розміри; макет, що росте з текстом | 4.20 |
| 11  | Діапазон часу переноситься у списку на два рядки (знайдено) | Текст ширший за фіксовану колонку | Коротша форма даних для вузького місця («до 19:00») | 4.16 |
| 12  | Обраний стан не чути в TalkBack (знайдено) | Стан передано лише кольором заливки | Стан у тексті назви: «…, обрано» | 4.20 |
| 13  | TalkBack читає номер черги перед іменем (знайдено) | Декоративні елементи в дереві доступності | `ExcludedWithChildren` для декоративних контейнерів | 4.20 |
| 14  | Повідомлення містить код правила або формат зберігання (знайдено) | Технічний текст потрапив в інтерфейс | Повідомлення кажуть, що зробити, без кодів і внутрішніх форматів | 5.17 |
| 15  | «1 візитів», «Записаний» для клієнтки (знайдено) | Рядкова інтерполяція без граматики | `StudioFormat.Plural`; безособові формулювання | 5.17, 4.16 |
| 16  | Число в інтерфейсі розійшлося з правилом домену | Інтерфейс повторює число з бізнес-правила | Інтерфейс описує наслідок, а не правило | 5.17 |

Таблиця 5.43 — Типові проблеми, їх симптоми, причини і рішення

За причинами ці проблеми утворюють чотири групи.

1.  **Час.** Проблеми 1–3 і 5 виникають через те, що між дією людини і результатом минає час, а код мовчки припускає, що нічого не змінилося. Їх неможливо помітити на швидкому пристрої розробника, тому їх ловлять тестами з керованими затримками, а не ручною перевіркою.

2.  **Життєвий цикл.** Проблеми 4, 6 і 9 пов'язані з тим, що об'єкт живе довше або коротше, ніж його логічне призначення: колір пережив зміну теми, ViewModel пережила клієнта, форма пережила реєстрацію.

3.  **Розмітка.** Проблеми 7, 8, 10 і 11 виникають, коли розмітка розрахована на конкретний розмір вмісту або на поведінку конкретної платформи. Їх видно лише в граничних умовах: на великому шрифті, довгому списку, іншій платформі.

4.  **Текст і доступність.** Проблеми 12–16 найрідше ламають застосунок і найчастіше дратують людей. Вони не з'являються в журналі помилок і не валять тести, якщо тести не перевіряють тексти. Саме тому в GymBooking тексти для людини, зокрема для читача екрана, перевіряються в тестах ViewModel так само, як дані.

Окремо про позначки «знайдено». Жодну з цих шести проблем не виявили автоматичні тести, і жодна не заважала застосунку працювати. Їх знайшли, коли описували кожен екран словами: щоб описати екран, треба уважно прочитати його розмітку й тексти, і в цей момент невідповідності стають очевидними. Для вашого проєкту з цього випливає практична порада: напишіть короткий опис кожного екрана від імені людини, яка ним користується, і перевірте, чи справді екран так поводиться.

## Підсумок частини 2

Застосунок студії живий. Стрічка днів перемикається, пошук чекає на паузу, помилка стоїть біля свого поля, подвійний дотик нічого не псує. Жоден із дванадцяти екранів не знає, хто його слухає, і тому всі дванадцять перевірено без телефона.

Поки що ядро й база живуть у тому самому телефоні. Але тренерка хоче бачити своїх людей із власного. Два телефони, одна студія: у лекції 6 між ViewModel і сценаріями з'явиться мережа.

### Запитання для самоперевірки

1. Чому ViewModel лежать в окремому проєкті, а не в теці проєкту MAUI?
2. Чим `ClassSessionId` дозволений у ViewModel, а `ClassSession` ні?
3. Що станеться, якщо в `CardByHand` змінити поле, а не властивість?
4. Чому картка заняття у списку не має `INotifyPropertyChanged`, а день у стрічці має?
5. Коли команді дозволяють паралельні запуски і що тоді захищає від плутанини?
6. Чому після скасування запису екран перечитує все?
7. Чим відрізняються невдале завантаження й невдала дія? Хто що показує?
8. Чому перший екран не є розкладом?
9. `await` стоїть на кожному рядку, а екран завмирає. Як таке можливо?
10. Навіщо кожному повідомленню власна область залежностей?
11. Чим `member` відрізняється від `../member`? Що побачить людина після «Назад»?
12. Навіщо номер версії захоплюють *до* `await`?
13. Чому `Validation` із кількома текстами потрапляє в банер, а не під поле?
14. Чому домен ніколи не дізнається про 03:30 ночі 28 березня?
15. Чому `FakeSender` кидає виняток на незнайоме повідомлення, а не повертає порожній успіх?

### Вправи

**А. За зразком**

1. Додайте в розклад напис «Занять: 3». Яка властивість має про нього повідомити? Спершу тест.
2. Передбачте вміст стека після `//main/schedule`, `session`, `member-picker`, `..`. Перевірте тестом для `RouteStack`.
3. Під'єднайте `BackgroundSender` до застосунку. Вам вистачить одного рядка реєстрації. Який тест доведе, що екран більше не чекає?

**Б. Самостійно**

4. **Вічне завантаження.** Екран запуску чекає на замок міграції, який ніхто не зніме. Обмежте підготовку десятьма секундами й покажіть стан `Error` із поясненням.
5. **Фокус на полі з помилкою.** Додайте до порту інтерфейсу метод, який після невдалого збереження оголошує першу помилку читачеві екрана. Адаптер, фейк, тест.
6. **Осіння повторена година.** Напишіть тест для заняття о 03:30 у ніч на 31 жовтня 2027 року. Який із двох моментів обирає застосунок? Запропонуйте текст підказки.
7. **Незбережена форма.** Людина заповнила п'ять полів і натиснула «Назад». Коли варто питати, а коли ні? Реалізуйте для форми «Нове заняття».

**В. Дослідження**

8. **Тест текстів.** Напишіть тест, який не пропустить у жодне повідомлення для людини код `BR-` чи `UC-`. Врахуйте діалоги ViewModel, а не лише помилки домену.
9. Замініть лічильник версій на `CancellationTokenSource`. Скільки рядків додалося, що сказав аналізатор і що змінилося в тестах?

### Словничок

| Термін | Англійською | Коротко |
|:---------|:---------|:------------|
| асинхронна команда | async command | вимикає кнопку, поки триває |
| відображення помилок на поля | error-to-field mapping | таблиця «код помилки, поле» |
| гасіння брязкоту | debounce | діяти після паузи в потоці подій |
| генератор вихідного коду | source generator | частина компілятора, яка дописує файли |
| декоратор | decorator | обгортка з тим самим інтерфейсом |
| захоплена залежність | captive dependency | довгоживучий об'єкт тримає короткоживучий |
| застаріла відповідь | stale response | відповідь на запитання, якого вже не ставлять |
| команда | command | дія разом із дозволом на неї |
| компільована прив'язка | compiled binding | назву властивості перевіряє компілятор |
| контекст прив'язки | binding context | джерело для елемента і його нащадків |
| корінь композиції | composition root | єдине місце, де з'єднують об'єкти |
| маршрут | route | текстова адреса сторінки |
| порт інтерфейсу | UI port | послуга екрана мовою застосунку |
| потік інтерфейсу | UI thread | єдиний потік, що малює екран |
| прив'язка даних | data binding | зв'язок між елементом і властивістю |
| скромний об'єкт | humble object | код, який важко тестувати, зведений до мінімуму |
| сповіщення про зміну | change notification | подія «ця властивість стала іншою» |
| стан гонитви | race condition | результат залежить від порядку завершення |
| стан екрана | page state | вантажу, показую, порожньо, помилка |
| тестовий двійник | test double | замінник залежності в тесті |

Таблиця 5.44 — Терміни лекції

### Що читати далі

**Якщо маєте вечір.** Стаття Фаулера про Presentation Model [9]: предок MVVM, описаний без жодної бібліотеки.

**Якщо маєте тиждень.** Документація MVVM Toolkit [8]. Відкривайте поруч згенерований код, і бібліотека перестане бути загадкою.

**Якщо хочете глибше.** Месарош [5] про тестових двійників, Земан і ван Дьорсен [7] про час життя об'єктів.


## Джерела

1. Reenskaug T. Models – Views – Controllers : technical note. Palo Alto : Xerox PARC, 1979.
2. Gossman J. Introduction to Model/View/ViewModel pattern for building WPF apps : blog post. Microsoft, 2005.
3. Async limitations. Microsoft.Data.Sqlite. *Microsoft Learn*. URL: https://learn.microsoft.com/dotnet/standard/data/sqlite/async
4. Wroblewski L. Inline Validation in Web Forms. *A List Apart*. 2009. URL: https://alistapart.com/article/inline-validation-in-web-forms/
5. Meszaros G. xUnit Test Patterns: Refactoring Test Code. Boston : Addison-Wesley, 2007.
6. Martin R. C. Clean Architecture: A Craftsman's Guide to Software Structure and Design. Boston : Prentice Hall, 2017.
7. Seemann M., van Deursen S. Dependency Injection Principles, Practices, and Patterns. Shelter Island : Manning, 2019.
8. Introduction to the MVVM Toolkit. *Microsoft Learn*. URL: https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/
9. Fowler M. Presentation Model. 2004. URL: https://martinfowler.com/eaaDev/PresentationModel.html
