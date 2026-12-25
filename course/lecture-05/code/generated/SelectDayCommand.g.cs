private AsyncRelayCommand<DayChipViewModel>? selectDayCommand;

public IAsyncRelayCommand<DayChipViewModel> SelectDayCommand =>
    selectDayCommand ??= new AsyncRelayCommand<DayChipViewModel>(
        new Func<DayChipViewModel, Task>(SelectDayAsync),
        AsyncRelayCommandOptions.AllowConcurrentExecutions);
