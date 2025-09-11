using RealEstateApp.Models;
using RealEstateApp.Services;
using RealEstateApp.Views;
using System.Windows.Input;
using System.Diagnostics;

namespace RealEstateApp.ViewModels;

[QueryProperty(nameof(PropertyListItem), "MyPropertyListItem")]
public class PropertyDetailPageViewModel : BaseViewModel
{
    private readonly IPropertyService service;
    public PropertyDetailPageViewModel(IPropertyService service)
    {
        this.service = service;
    }

    Property property;
    public Property Property { get => property; set { SetProperty(ref property, value); } }

    bool _isReading;

    public bool IsReading
    {
        get => _isReading;
        set => SetProperty(ref _isReading, value);
    }

    Agent agent;
    public Agent Agent { get => agent; set { SetProperty(ref agent, value); } }


    PropertyListItem propertyListItem;
    public PropertyListItem PropertyListItem
    {
        set
        {
            SetProperty(ref propertyListItem, value);

            Property = propertyListItem.Property;
            Agent = service.GetAgents().FirstOrDefault(x => x.Id == Property.AgentId);
        }
    }

    private Command editPropertyCommand;
    public ICommand EditPropertyCommand => editPropertyCommand ??= new Command(async () => await GotoEditProperty(property));
    async Task GotoEditProperty(Property property)
    {
        await Shell.Current.GoToAsync($"{nameof(AddEditPropertyPage)}?mode=editproperty", true, new Dictionary<string, object>
        {
            {"MyProperty", property }
        });
    }

    private CancellationTokenSource _ttsCts;

    private Command readDescriptionCommand;
    public ICommand ReadDescriptionCommand => readDescriptionCommand ??= new Command(async () => await ReadDescription());

    private Command stopReadingCommand;
    public ICommand StopReadingCommand => stopReadingCommand ??= new Command(StopReading);


    async private Task ReadDescription()
    {
        IsReading = true;
        _ttsCts = new CancellationTokenSource();
        try
        {
            var locales = await TextToSpeech.Default.GetLocalesAsync();
            var selectedLocale = locales.FirstOrDefault(locale =>
                !string.IsNullOrEmpty(locale.Language) &&
                locale.Language.StartsWith("en", StringComparison.OrdinalIgnoreCase))
                ?? locales.FirstOrDefault();

            var options = new SpeechOptions
            {
                Volume = 1.0f,
                Pitch = 1.0f,
                Locale = selectedLocale
            };

            await TextToSpeech.Default.SpeakAsync(Property.Description, options, _ttsCts.Token);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Unable to read description: {ex.Message}");
            await Shell.Current.DisplayAlert("Error!", ex.Message, "OK");
        }
        finally
        {
            IsReading = false;
            _ttsCts?.Dispose();
            _ttsCts = null;
        }
    }

    private void StopReading()
    {
        _ttsCts?.Cancel();
        _isReading = false;
    }

    public ICommand OpenMapCommand => new Command(async () => await OnOpenMap());
    public ICommand NavigateMapCommand => new Command(async () => await OnNavigateMap());

    private async Task OnOpenMap()
    {
    if (Property == null || Property.Latitude == 0 || Property.Longitude == 0) return;

        try
        {
            var location = new Location(Property.Latitude.GetValueOrDefault(0), Property.Longitude.GetValueOrDefault(0));
            var options = new MapLaunchOptions { Name = Property.Address };
            await Map.OpenAsync(location, options);
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Error", $"Cannot open map: {ex.Message}", "OK");
        }
    }
    
    private async Task OnNavigateMap()
    {
    if (Property == null || Property.Latitude == 0 || Property.Longitude == 0) return;

        try
        {
            var location = new Location(Property.Latitude.GetValueOrDefault(0), Property.Longitude.GetValueOrDefault(0));
            var options = new MapLaunchOptions
            {
                Name = Property.Address,
                NavigationMode = NavigationMode.Driving
            };
            await Map.OpenAsync(location, options);
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Error", $"Cannot open navigation: {ex.Message}", "OK");
        }
    }

}
