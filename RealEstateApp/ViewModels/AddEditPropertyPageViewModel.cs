using RealEstateApp.Models;
using RealEstateApp.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace RealEstateApp.ViewModels;

[QueryProperty(nameof(Mode), "mode")]
[QueryProperty(nameof(Property), "MyProperty")]
public class AddEditPropertyPageViewModel : BaseViewModel
{
    readonly IPropertyService service;

    public AddEditPropertyPageViewModel(IPropertyService service)
    {
        this.service = service;
        Agents = new ObservableCollection<Agent>(service.GetAgents());

    Battery.Default.BatteryInfoChanged += OnBatteryInfoChanged;
    Battery.Default.EnergySaverStatusChanged += OnEnergySaverStatusChanged;
    }

    public string Mode { get; set; }

    #region PROPERTIES
    public ObservableCollection<Agent> Agents { get; }

    private Property _property;
    public Property Property
    {
        get => _property;
        set
        {
            SetProperty(ref _property, value);
            Title = Mode == "newproperty" ? "Add Property" : "Edit Property";

            if (_property.AgentId != null)
            {
                SelectedAgent = Agents.FirstOrDefault(x => x.Id == _property?.AgentId);
            }
        }
    }

    private Agent _selectedAgent;
    public Agent SelectedAgent
    {
        get => _selectedAgent;
        set
        {
            if (Property != null)
            {
                SetProperty(ref _selectedAgent, value);
                Property.AgentId = _selectedAgent?.Id;
            }
        }
    }

    string statusMessage;
    public string StatusMessage
    {
        get { return statusMessage; }
        set { SetProperty(ref statusMessage, value); }
    }

    Color statusColor;
    public Color StatusColor
    {
        get { return statusColor; }
        set { SetProperty(ref statusColor, value); }
    }
    #endregion


    private Command savePropertyCommand;
    public ICommand SavePropertyCommand => savePropertyCommand ??= new Command(async () => await SaveProperty());
    private async Task SaveProperty()
    {
        if (IsValid() == false)
        {
            StatusMessage = "Please fill in all required fields";
            StatusColor = Colors.Red;
            try
            {
                Vibration.Default.Vibrate(TimeSpan.FromSeconds(5));
            }
            catch (FeatureNotSupportedException)
            {
                await Shell.Current.DisplayAlert("Vibration Not Supported", "Vibration is not available on this device or simulator.", "OK");
            }
            catch (Exception)
            {
                await Shell.Current.DisplayAlert("Vibration Error", "An error occurred while trying to vibrate the device.", "OK");
            }
        }
        else
        {
            service.SaveProperty(Property);
            await Shell.Current.GoToAsync("///propertylist");
        }
    }

    public bool IsValid()
    {
        if (string.IsNullOrEmpty(Property.Address)
            || Property.Beds == null
            || Property.Price == null
            || Property.AgentId == null)
            return false;
        return true;
    }

    private Command cancelSaveCommand;
    public ICommand CancelSaveCommand => cancelSaveCommand ??= new Command(() => Cancel());

    private void Cancel()
    {
        Vibration.Default.Cancel();
        Shell.Current.GoToAsync("..");
    }

    private Command getLocationCommand;
    public ICommand GetLocationCommand => getLocationCommand ??= new Command(async () => await GetCurrentLocation());

    private bool _isCheckingLocation;
    public bool IsCheckingLocation
    {
        get { return _isCheckingLocation; }
        set { SetProperty(ref _isCheckingLocation, value); }
    }

    private async Task GetCurrentLocation()
    {
        try
        {
            _isCheckingLocation = true;

            GeolocationRequest request = new(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10));

            Location location = await Geolocation.Default.GetLocationAsync(request);

            if (location != null)
            {
                IEnumerable<Placemark> placemarks = await Geocoding.Default.GetPlacemarksAsync(location.Latitude, location.Longitude);
                Placemark placemark = placemarks?.FirstOrDefault();

                Property.Address = $"{placemark.Thoroughfare} {placemark.SubThoroughfare}, {placemark.Locality} {placemark.PostalCode} {placemark.CountryName}";

                Property.Latitude = location.Latitude;
                Property.Longitude = location.Longitude;
                OnPropertyChanged(nameof(Property));
            }

        }

        catch (FeatureNotSupportedException)
        {
            // Handle not supported on device exception
        }
        catch (FeatureNotEnabledException)
        {
            // Handle not enabled on device exception
        }
        catch (PermissionException)
        {
            // Handle permission exception
        }
        catch (Exception)
        {
            // Unable to get location
        }
        finally
        {
            _isCheckingLocation = false;
        }
    }

    private Command getAddressLocationCommand;
    public ICommand GetAddressLocationCommand => getAddressLocationCommand ??= new Command(async () => await GetAddressLocation());
    private async Task GetAddressLocation()
    {
        if (_isCheckingLocation)
        {
            await Shell.Current.DisplayAlert(
                "Location Lookup In Progress",
                "We are already checking the address. Please wait a moment and try again.",
                "OK");
            return;
        }

        try
        {
            _isCheckingLocation = true;
            StatusMessage = "Looking up address location...";
            StatusColor = Colors.Yellow;

            if (string.IsNullOrWhiteSpace(Property?.Address))
            {
                await Shell.Current.DisplayAlert(
                    "Address Required",
                    "Please enter a valid address before searching for its location.",
                    "OK");
                return;
            }

            var locations = await Geocoding.Default.GetLocationsAsync(Property.Address);
            var location = locations?.FirstOrDefault();

            if (location == null)
            {
                await Shell.Current.DisplayAlert(
                    "Address Not Found",
                    "We couldn't find a location for the address you entered. Please check the address and try again.",
                    "OK");
                return;
            }

            Property.Latitude = location.Latitude;
            Property.Longitude = location.Longitude;
            OnPropertyChanged(nameof(Property));
        }
        catch (Exception)
        {
            await Shell.Current.DisplayAlert(
                "Location Lookup Failed",
                "Something went wrong while searching for the address. Please review your input and try again.",
                "OK");
        }
        finally
        {
            _isCheckingLocation = false;
            StatusMessage = string.Empty;
        }
    }

    // Battery event handler: updates status based on charge and charging state
    private void OnBatteryInfoChanged(object sender, BatteryInfoChangedEventArgs e)
    {
        switch (e.State)
        {
            case BatteryState.Charging:
                StatusMessage = "Battery is charging.";
                StatusColor = Colors.Yellow;
                break;
            default:
                if (e.ChargeLevel < 0.2)
                {
                    StatusMessage = "Battery low, please connect to a power source.";
                    StatusColor = Colors.Red;
                }
                break;
        }
    }

    // Battery event handler: updates status if energy saver is enabled
    private void OnEnergySaverStatusChanged(object sender, EnergySaverStatusChangedEventArgs e)
    {
        if (e.EnergySaverStatus == EnergySaverStatus.On)
        {
            StatusMessage = "Energy saver is on, some features may be limited.";
            StatusColor = Colors.Green;
        }
    }

    private Command _toggleLightsCommand;
    public ICommand ToggleLightsCommand => _toggleLightsCommand ??= new Command(async () => await ToggleLightsAsync());

    private bool _lightsOn = false;

    // Toggles the device flashlight on or off
    private async Task ToggleLightsAsync()
    {
        try
        {
            if (_lightsOn)
            {
                await Flashlight.Default.TurnOffAsync();
                StatusMessage = "Flashlight turned off.";
                StatusColor = Colors.Gray;
            }
            else
            {
                await Flashlight.Default.TurnOnAsync();
                StatusMessage = "Flashlight turned on.";
                StatusColor = Colors.Yellow;
            }
            _lightsOn = !_lightsOn;
        }
        catch (FeatureNotSupportedException)
        {
            await Shell.Current.DisplayAlert("Flashlight Not Supported", "Flashlight is not available on this device or simulator.", "OK");
        }
        catch (PermissionException)
        {
            await Shell.Current.DisplayAlert("Permission Denied", "Flashlight permission was denied.", "OK");
        }
        catch (Exception)
        {
            await Shell.Current.DisplayAlert("Flashlight Error", "An error occurred while toggling the flashlight.", "OK");
        }
    }

}
