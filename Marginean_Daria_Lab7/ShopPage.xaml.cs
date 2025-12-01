using System;
using System.Linq;
using Microsoft.Maui.Devices.Sensors; // Pentru Geolocation
using Microsoft.Maui.ApplicationModel; // Pentru Map
using Microsoft.Maui.Controls;
using Plugin.LocalNotification; 
using Marginean_Daria_Lab7.Models; 

namespace Marginean_Daria_Lab7;

public partial class ShopPage : ContentPage
{
    public ShopPage()
    {
        InitializeComponent();
    }
    
    async void OnSaveButtonClicked(object sender, EventArgs e)
    {
        var shop = (Shop)BindingContext;
        await App.Database.SaveShopAsync(shop);
        await Navigation.PopAsync();
    }
    async void OnShowMapButtonClicked(object sender, EventArgs e)
{
    try
    {
        var shop = (Shop)BindingContext;
        var address = shop.Adress;
        
        // 1. Gasim locatia magazinului
        var locations = await Geocoding.GetLocationsAsync(address);
        var shopLocation = locations?.FirstOrDefault();

        if (shopLocation != null)
        {
            // 2. CEREM PERMISIUNEA DE LOCATIE
            var statusLoc = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (statusLoc != PermissionStatus.Granted)
            {
                statusLoc = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            }

            // 3. CEREM PERMISIUNEA DE NOTIFICARI (OBLIGATORIU PT ANDROID 13+)
            if (DeviceInfo.Platform == DevicePlatform.Android && DeviceInfo.Version.Major >= 13)
            {
                // Verificam daca avem voie sa trimitem notificari
                var notifStatus = await LocalNotificationCenter.Current.AreNotificationsEnabled();
                if (!notifStatus)
                {
                    await LocalNotificationCenter.Current.RequestNotificationPermission();
                }
            }

            // 4. Calculam distanta
            if (statusLoc == PermissionStatus.Granted)
            {
                var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10));
                var myLocation = await Geolocation.GetLastKnownLocationAsync() ?? await Geolocation.GetLocationAsync(request);

                if (myLocation != null)
                {
                    var distance = myLocation.CalculateDistance(shopLocation, DistanceUnits.Kilometers);
                    
                    // DEBUG: Vezi pe ecran distanta exacta
                    await DisplayAlert("Info", $"Distanta este: {distance:F2} km", "OK");

                    if (distance < 5)
                    {
                        var notifRequest = new NotificationRequest
                        {
                            NotificationId = 100,
                            Title = "Ai de facut cumparaturi!",
                            Description = address,
                            Schedule = new NotificationRequestSchedule
                            {
                                NotifyTime = DateTime.Now.AddSeconds(1) // Notificare dupa 1 secunda
                            }
                        };
                        await LocalNotificationCenter.Current.Show(notifRequest);
                    }
                }
            }
            
            // 5. Deschidem harta
            var options = new MapLaunchOptions { Name = "Magazinul meu preferat" };
            await Map.OpenAsync(shopLocation, options);
        }
    }
    catch (Exception ex)
    {
        await DisplayAlert("Eroare", ex.Message, "OK");
    }
}
    
    async void OnDeleteButtonClicked(object sender, EventArgs e)
    {
        var shop = (Shop)BindingContext;
        
        bool answer = await DisplayAlert("Confirmare", "Sigur vrei să ștergi magazinul?", "Da", "Nu");
        
        if (answer)
        {
            await App.Database.DeleteShopAsync(shop);
            await Navigation.PopAsync();
        }
    }
}