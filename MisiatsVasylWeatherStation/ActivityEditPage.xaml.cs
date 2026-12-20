namespace MisiatsVasylWeatherStation
{
    [QueryProperty(nameof(ActivityId), "id")]
    public partial class ActivityEditPage : ContentPage
    {
        private WeatherViewModel _viewModel;
        private string _activityId = "";
        private bool _isEditing = false;

        public string ActivityId
        {
            get => _activityId;
            set => _activityId = value ?? "";
        }

        public ActivityEditPage()
        {
            InitializeComponent();
            _viewModel = App.MainViewModel;
            BindingContext = _viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            if (!_viewModel.IsLoaded)
            {
                await _viewModel.LoadDataAsync();
            }

            if (!string.IsNullOrWhiteSpace(_activityId))
            {
                var existing = _viewModel.Activities.FirstOrDefault(a => a.Id == _activityId);
                if (existing != null)
                {
                    _isEditing = true;
                    HeaderLabel.Text = "Edit Activity";
                    Title = "Edit Activity";
                    TitleEntry.Text = existing.Title;
                    CityPicker.SelectedItem = _viewModel.Locations.FirstOrDefault(l => l.Name == existing.CityName);
                    ActivityDatePicker.Date = existing.Date;
                    CategoryPicker.SelectedItem = existing.Category;
                    NotesEditor.Text = existing.Notes;
                    DeleteButton.IsVisible = true;
                    return;
                }
            }

            _isEditing = false;
            HeaderLabel.Text = "New Activity";
            Title = "New Activity";
            CityPicker.SelectedItem = _viewModel.SelectedLocation ?? _viewModel.Locations.FirstOrDefault();
            ActivityDatePicker.Date = DateTime.Today.AddDays(1);
            CategoryPicker.SelectedIndex = 0;
            DeleteButton.IsVisible = false;
        }

        private async void SaveButton_Clicked(object sender, EventArgs e)
        {
            string title = TitleEntry.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(title))
            {
                await DisplayAlertAsync("Missing Title", "Please enter an activity title.", "OK");
                return;
            }

            var selectedCity = CityPicker.SelectedItem as LocationItem;
            if (selectedCity == null)
            {
                await DisplayAlertAsync("Missing City", "Please choose a city.", "OK");
                return;
            }

            DateTime chosenDate = ActivityDatePicker.Date is DateTime d ? d : DateTime.Today;
            string category = CategoryPicker.SelectedItem as string ?? "Outdoor";

            var activity = new WeatherActivity
            {
                Id = _isEditing ? _activityId : Guid.NewGuid().ToString(),
                Title = title,
                CityName = selectedCity.Name,
                Date = chosenDate,
                Category = category,
                Notes = NotesEditor.Text?.Trim() ?? ""
            };

            await _viewModel.AddOrUpdateActivityAsync(activity);
            await Shell.Current.GoToAsync("..");
        }

        private async void DeleteButton_Clicked(object sender, EventArgs e)
        {
            bool confirm = await DisplayAlertAsync("Delete Activity", "Are you sure you want to delete this activity?", "Delete", "Cancel");
            if (!confirm) return;

            await _viewModel.DeleteActivityAsync(_activityId);
            await Shell.Current.GoToAsync("..");
        }
    }
}