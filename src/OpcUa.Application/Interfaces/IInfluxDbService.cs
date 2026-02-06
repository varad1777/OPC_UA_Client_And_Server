using System.Collections.Generic;
using System.Threading.Tasks;
using OpcUa.Application.DTOs;

namespace OpcUa.Application.Interfaces
{
    public interface IInfluxDbService
    {
        Task<bool> TestConnectionAsync();
        Task WriteSensorDataAsync(SensorReadingDto reading);
        Task WriteSensorReadingsAsync(List<SensorReadingDto> readings);
    }
}