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
            Vibration.Default.Vibrate(TimeSpan.FromSeconds(5));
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

        catch (FeatureNotSupportedException fnsEx)
        {
            // Handle not supported on device exception
        }
        catch (FeatureNotEnabledException fneEx)
        {
            // Handle not enabled on device exception
        }
        catch (PermissionException pEx)
        {
            // Handle permission exception
        }
        catch (Exception ex)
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


}
