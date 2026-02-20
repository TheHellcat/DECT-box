
using UserExtensionManager;
using UserExtensionManager.Core;
using UserExtensionManager.Mitel;
using UserExtensionManager.Model.OmmAxi.Events;
using Microsoft.Extensions.DependencyInjection;
using UserExtensionManager.Handlers;
using UserExtensionManager.Mitel.Events;
using UserExtensionManager.Model.OmmAxi;
using UserExtensionManager.Utilities;

/*                                                                                           *\
 *                                                                                           *
 *  ALL THE MESS DOWN BELOW IS ONLY TO TEST AND TRY OUT THE SO FAR DONE IMPLEMENTATIONS      *
 *  Better just ignore it, it'll be gone and deleted, eventually                             *
 *                                                                                           *
 *  To all those now yelling at their monitors "THAT'S WHAT UNIT TESTS ARE FOR, YOU IDIOT":  *
 *  Yes, you're right. And they shall be done!                                               *
 *                                                                                           *
\*                                                                                           */

ServiceCollection services = new ServiceCollection();
services.AddSingleton<Config>();
services.AddSingleton<Logger>();
services.AddTransient<ConnectionChannelHandler>();
services.AddSingleton<OmmEventReceiver>();
services.AddSingleton<OmmRequestHandler>();
ServiceProvider serviceProvider = services.BuildServiceProvider();

Logger logger = serviceProvider.GetRequiredService<Logger>();
logger.LogLevel = Logger.LogLevelDebug;
logger.AddModuleClassNameMapping( typeof(UserExtensionManager.Mitel.OmmEventReceiver).FullName, "EVTRCV" );
logger.AddModuleClassNameMapping( typeof(UserExtensionManager.Mitel.OmmRequestHandler).FullName, "REQHAN" );

Config config = serviceProvider.GetRequiredService<Config>();
config.OmmIp = "314.159.265.359";
config.OmmPassword = "SuperDuperSecretAdminPasswordThatDefinitlyIsNotSuppoedToBeInAGitRepo";

OmmRequestHandler requestHandler = serviceProvider.GetRequiredService<OmmRequestHandler>();
Test.RequestHandler = requestHandler;

OmmEventReceiver eventReceiver = serviceProvider.GetRequiredService<OmmEventReceiver>();
eventReceiver.EventPpState += Test.PpState;
eventReceiver.EventDectSubscriptionMode += Test.DectSubscriptionMode;

await Task.Delay(2000);
Test.EnableSubscription();

while(true) {}

class Test
{
    public static OmmRequestHandler RequestHandler { get; set; }

    public static void PpState(object? sender, EventPpStateArgs args)
    {
        Console.WriteLine("");
        Console.WriteLine("  *** PPState Event triggered for PPN #" + args.Ppn + " ***");
        Console.WriteLine("");
    }

    public static void DectSubscriptionMode(object? sender, EventDectSubscriptionModeArgs args)
    {
        if( args.Mode == "Off" )
        {
            Console.WriteLine("");
            Console.WriteLine("  *** DECT SUBSCRIPTION HAS BEEN DISABLED!!! ***");
            Console.WriteLine("");

            Console.WriteLine("Trying to re-enable");
            Test.EnableSubscription();
        }

        if( args.Mode == "Configured" )
        {
            Console.WriteLine("DECT subscription is ENABLED :-)");
        }
    }

    public static async void EnableSubscription()
    {
        int seq;

        SetDevAutoCreateRequest setDevAutoCreateRequest = new SetDevAutoCreateRequest();
        SetDectSubscriptionModeRequest setDectSubscriptionModeRequest = new SetDectSubscriptionModeRequest();
        seq = Test.RequestHandler.SendRequest( setDevAutoCreateRequest );
        Test.RequestHandler.SendRequest( setDectSubscriptionModeRequest );
        Console.WriteLine("Re-enable requests sent");

        //await Task.Delay(2000);
        SetDevAutoCreateResponse setDevAutoCreateResponse = await Test.RequestHandler.WaitForResponseAsync<SetDevAutoCreateResponse>(seq);
        Console.WriteLine(setDevAutoCreateResponse.Enabled);
    }
}
