using UserExtensionManager.Model.OmmAxi.Events;

namespace UserExtensionManager.Mitel;

public class EventTypeFactory
{
    private static readonly Dictionary<string, Type> EventTypeMap = new Dictionary<string, Type>
    {
        { "EventPPState", typeof(EventPpState) },
        { "EventDECTSubscriptionMode", typeof(EventDectSubscriptionMode) }
        /*
        { "EventPPUserCnf", typeof(EventPPUserCnf) },
        { "EventPPDevCnf", typeof(EventPPDevCnf) },
        { "EventRFPState", typeof(EventRFPState) },
        { "OpenResp", typeof(OpenResponse) },
        { "SubscribeResp", typeof(SubscribeResponse) },
        { "GetPPStateResp", typeof(GetPPStateResponse) },
        { "PingResp", typeof(PingResponse) }
        */
    };

    public static Type? GetEventType(string eventName)
    {
        return EventTypeMap.TryGetValue(eventName, out var type) ? type : null;
    }
}
