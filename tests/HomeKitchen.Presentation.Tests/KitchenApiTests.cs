using HomeKitchen.Maui;

namespace HomeKitchen.Presentation.Tests;

public sealed class KitchenApiTests
{
    [Theory]
    [InlineData("https://projectdomain.ru/kitchen/", "https://projectdomain.ru/kitchen/api/photos/example")]
    [InlineData("https://projectdomain.ru/kitchen", "https://projectdomain.ru/kitchen/api/photos/example")]
    [InlineData("http://10.0.2.2:5278/", "http://10.0.2.2:5278/api/photos/example")]
    public void Stored_photo_stays_under_the_api_base_path(string baseAddress, string photoAddress)
    {
        var client = new KitchenApi(baseAddress);

        Assert.Equal(new Uri(photoAddress), client.Photo("/api/photos/example").Uri);
    }
}
