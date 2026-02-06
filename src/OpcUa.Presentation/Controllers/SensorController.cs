using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using OpcUa.Application.Common.Models;
using OpcUa.Application.DTOs;
using OpcUa.Application.Interfaces;
using OpcUa.Application.Services;

namespace OpcUa.Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SensorController : ControllerBase
    {
        private readonly IOpcUaService _opcUaService;
        private readonly IPubSubService _pubSubService;
        private readonly ILogger<SensorController> _logger;
        private readonly OpcSubscriptionBridge _bridge;

        public SensorController(
            IOpcUaService opcUaService,
            IPubSubService pubSubService,
            OpcSubscriptionBridge bridge,
            ILogger<SensorController> logger)
        {
            _opcUaService = opcUaService;
            _pubSubService = pubSubService;
            _bridge = bridge;
            _logger = logger;
        }

        /// <summary>
        /// Health check endpoint - shows OPC UA and InfluxDB status
        /// </summary>
        [HttpGet("health")]
        public IActionResult Health()
        {
            var response = new ApiResponse<object>
            {
                Success = _opcUaService.IsConnected,
                Message = _opcUaService.IsConnected ? "System healthy" : "OPC UA disconnected",
                Data = new
                {
                    OpcUaConnected = _opcUaService.IsConnected,
                    SubscriptionsActive = _pubSubService.GetSubscriptionCount
                }
            };

            return Ok(response);
        }

        /// <summary>
        /// Get all sensors with current values
        /// </summary>
        [HttpGet("all")]
        public async Task<IActionResult> GetAllSensors()
        {
            try
            {
                _logger.LogInformation("📊 Request: Get all sensors");

                var data = await _opcUaService.ReadAllSensorsAsync();

                var response = new ApiResponse<object>
                {
                    Success = true,
                    Message = "All sensors read successfully",
                    Data = data
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error reading sensors: {ex.Message}");

                var response = new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Error: {ex.Message}",
                    Data = null
                };

                return BadRequest(response);
            }
        }

        /// <summary>
        /// Read a specific sensor
        /// </summary>
        [HttpGet("read")]
        public async Task<IActionResult> ReadSensor(
            [FromQuery] string plant,
            [FromQuery] string line,
            [FromQuery] string machine,
            [FromQuery] string sensor)
        {
            try
            {
                if (string.IsNullOrEmpty(plant) || string.IsNullOrEmpty(line) ||
                    string.IsNullOrEmpty(machine) || string.IsNullOrEmpty(sensor))
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Missing required parameters: plant, line, machine, sensor",
                        Data = null
                    });
                }

                _logger.LogInformation($"📊 Request: Read {plant}/{line}/{machine}/{sensor}");

                var reading = await _opcUaService.ReadSensorAsync(plant, line, machine, sensor);

                var response = new ApiResponse<SensorReadingDto>
                {
                    Success = true,
                    Message = "Sensor read successfully",
                    Data = reading
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error reading sensor: {ex.Message}");

                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Error: {ex.Message}",
                    Data = null
                });
            }
        }

        /// <summary>
        /// Write a value to a sensor
        /// </summary>
        [HttpPost("write")]
        public async Task<IActionResult> WriteSensor([FromBody] WriteSensorRequest request)
        {
            try
            {
                if (request == null || string.IsNullOrEmpty(request.Plant) ||
                    string.IsNullOrEmpty(request.Sensor))
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Invalid request - required fields: plant, line, machine, sensor, value",
                        Data = null
                    });
                }

                _logger.LogInformation($"✍️  Request: Write {request.Value} to {request.Sensor}");

                var success = await _opcUaService.WriteSensorAsync(
                    request.Plant,
                    request.Line,
                    request.Machine,
                    request.Sensor,
                    request.Value);

                var response = new ApiResponse<object>
                {
                    Success = success,
                    Message = success ? "Value written successfully" : "Write operation failed",
                    Data = new { Written = success }
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error writing sensor: {ex.Message}");

                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Error: {ex.Message}",
                    Data = null
                });
            }
        }

        /// <summary>
        /// Subscribe to real-time sensor updates (Pub/Sub)
        /// </summary>
        [HttpPost("subscribe")]
            public async Task<IActionResult> SubscribeToSensor([FromBody] SubscribeSensorRequest request)
            {
                // 1. Register PubSub listener
                var subscription = await _pubSubService.SubscribeToSensorAsync(
                    request.Plant,
                    request.Line,
                    request.Machine,
                    request.Sensor,
                    async reading =>
                    {
                        _logger.LogInformation(
                            $"🔥 SUB DATA → {reading.Plant}/{reading.Line}/{reading.Machine}/{reading.Sensor} = {reading.Value}");
                    });

                // 2. Start OPC UA subscription
                await _bridge.SubscribeAsync(
                    request.Plant,
                    request.Line,
                    request.Machine,
                    request.Sensor,
                    request.NodeId);

                return Ok(subscription);
            }


        /// <summary>
        /// Unsubscribe from sensor updates
        /// </summary>
        [HttpPost("unsubscribe")]
        public async Task<IActionResult> UnsubscribeFromSensor([FromQuery] string subscriptionId)
        {
            try
            {
                if (string.IsNullOrEmpty(subscriptionId))
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Subscription ID is required",
                        Data = null
                    });
                }

                _logger.LogInformation($"Request: Unsubscribe {subscriptionId}");

                await _pubSubService.UnsubscribeAsync(subscriptionId);

                var response = new ApiResponse<object>
                {
                    Success = true,
                    Message = "Unsubscribed successfully",
                    Data = null
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error unsubscribing: {ex.Message}");

                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Error: {ex.Message}",
                    Data = null
                });
            }
        }

        /// <summary>
        /// Get all active subscriptions
        /// </summary>
        [HttpGet("subscriptions")]
        public IActionResult GetActiveSubscriptions()
        {
            try
            {
                _logger.LogInformation("Request: Get active subscriptions");

                var subscriptions = _pubSubService.GetActiveSubscriptions();

                var response = new ApiResponse<object>
                {
                    Success = true,
                    Message = $"Found {subscriptions.Count} active subscriptions",
                    Data = new
                    {
                        Count = subscriptions.Count,
                        Subscriptions = subscriptions
                    }
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error getting subscriptions: {ex.Message}");

                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Error: {ex.Message}",
                    Data = null
                });
            }
        }
    }

    /// <summary>
    /// Request model for writing sensor values
    /// </summary>
    public class WriteSensorRequest
    {
        public string Plant { get; set; }
        public string Line { get; set; }
        public string Machine { get; set; }
        public string Sensor { get; set; }
        public object Value { get; set; }
    }
}