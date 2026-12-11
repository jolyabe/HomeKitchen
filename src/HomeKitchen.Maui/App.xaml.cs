using System.Reflection;
using HomeKitchen.Presentation;

namespace HomeKitchen.Maui;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
#if KITCHEN_DEMO
		IKitchenData data = new DemoKitchen(DateOnly.FromDateTime(DateTime.Today));
#elif KITCHEN_LOCAL_API
		IKitchenData data = new KitchenApi(DeviceInfo.Platform == DevicePlatform.Android
			? "http://10.0.2.2:5278/" : "http://localhost:5278/");
#else
		var baseAddress = typeof(App).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
			.Single(attribute => attribute.Key == "KitchenApiBaseUrl").Value!;
		IKitchenData data = new KitchenApi(baseAddress);
#endif
		return new Window(new KitchenShell(data));
	}
}
