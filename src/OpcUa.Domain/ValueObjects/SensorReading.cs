using System;
using OpcUa.Domain.Enums;

namespace OpcUa.Domain.ValueObjects
{
    public record SensorReading(
        string Plant,
        string Line,
        string Machine,
        string SensorName,
        double? Value,
        string Unit,
        DateTime Timestamp,
        string Status,
        DataReadMode ReadMode
    );
}