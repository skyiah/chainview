using System;

namespace ChainView;

public sealed record CanFrame(
    
    uint CanId,
    
    byte[] Payload,
    
    DateTime TimestampUtc
);