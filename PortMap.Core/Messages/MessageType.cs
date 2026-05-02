namespace PortMap.Core.Messages;

public enum MessageType
{
    Heartbeat = 0,
    HeartbeatAck = 1,
    
    CreateMapping = 10,
    CreateMappingAck = 11,
    
    RemoveMapping = 20,
    RemoveMappingAck = 21,
    
    ListMappings = 30,
    ListMappingsAck = 31,
    
    NewConnection = 40,
    Data = 50,
    CloseConnection = 60,
    
    Error = 99
}
