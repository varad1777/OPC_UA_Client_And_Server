using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using InfluxDB.Client;
using InfluxDB.Client.Api.Domain;
using InfluxDB.Client.Writes;
using OpcUa.Application.Configuration;
using OpcUa.Application.DTOs;

namespace OpcUa.Infrastructure.Database
{
    public interface IInfluxDbClient
    {
        Task<bool> TestConnectionAsync();
        Task WriteSensorReadingAsync(SensorReadingDto reading);
        Task WriteSensorReadingsAsync(List<SensorReadingDto> readings);
    }

    public class InfluxDbClient : IInfluxDbClient
    {
        private readonly string _url;
        private readonly string _token;
        private readonly string _org;
        private readonly string _bucket;

        public InfluxDbClient(InfluxDbConfig config)
        {
            _url = config.Url;
            _token = config.Token;
            _org = config.Org;
            _bucket = config.Bucket;
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                using (var client = new InfluxDBClient(_url, _token))
                {
                    var readApi = client.GetQueryApi();
                    var query = $"from(bucket: \"{_bucket}\") |> range(start: -1h) |> limit(n: 1)";
                    
                    await readApi.QueryAsync(query, _org);
                    Console.WriteLine("✓ InfluxDB connection test passed");
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️  InfluxDB Test Error: {ex.Message}");
                return false;
            }
        }

        public async Task WriteSensorReadingAsync(SensorReadingDto reading)
        {
            try
            {
                using (var client = new InfluxDBClient(_url, _token))
                {
                    var writeApi = client.GetWriteApiAsync();

                    var point = PointData
                        .Measurement("sensor_reading")
                        .Tag("plant", reading.Plant)
                        .Tag("line", reading.Line)
                        .Tag("machine", reading.Machine)
                        .Tag("sensor", reading.SensorName)
                        .Tag("unit", reading.Unit)
                        .Tag("read_mode", reading.ReadMode)
                        .Field("value", reading.Value ?? 0.0)
                        .Field("status", reading.Status)
                        .Timestamp(reading.Timestamp, WritePrecision.Ns);

                    await writeApi.WritePointAsync(point, _bucket, _org);

                    Console.WriteLine($"💾 Written: {reading.SensorName} = {reading.Value}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️  Error writing to InfluxDB: {ex.Message}");
            }
        }

        public async Task WriteSensorReadingsAsync(List<SensorReadingDto> readings)
        {
            try
            {
                using (var client = new InfluxDBClient(_url, _token))
                {
                    var writeApi = client.GetWriteApiAsync();
                    var points = new List<PointData>();

                    foreach (var reading in readings)
                    {
                        if (reading.Value == null)
                            continue;

                        var point = PointData
                            .Measurement("sensor_reading")
                            .Tag("plant", reading.Plant)
                            .Tag("line", reading.Line)
                            .Tag("machine", reading.Machine)
                            .Tag("sensor", reading.SensorName)
                            .Tag("unit", reading.Unit)
                            .Tag("read_mode", reading.ReadMode)
                            .Field("value", reading.Value ?? 0.0)
                            .Field("status", reading.Status)
                            .Timestamp(reading.Timestamp, WritePrecision.Ns);

                        points.Add(point);
                    }

                    if (points.Count > 0)
                    {
                        await writeApi.WritePointsAsync(points, _bucket, _org);
                        Console.WriteLine($"💾 Written {points.Count} points to InfluxDB");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️  Error writing to InfluxDB: {ex.Message}");
            }
        }
    }
}