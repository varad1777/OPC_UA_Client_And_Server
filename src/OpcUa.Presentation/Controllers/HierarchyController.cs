using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using OpcUa.Application.Common.Models;
using OpcUa.Application.DTOs;
using OpcUa.Application.Interfaces;
using OpcUa.Application.Configuration;


namespace OpcUa.Presentation.Controllers
{
    [ApiController]
    [Route("api/hierarchy")]
    public class HierarchyController : ControllerBase
    {
        private readonly IOpcUaService _opcUaService;
        private readonly ILogger<HierarchyController> _logger;

        public HierarchyController(
            IOpcUaService opcUaService,
            ILogger<HierarchyController> logger)
        {
            _opcUaService = opcUaService;
            _logger = logger;
        }

        /// <summary>
        /// Get hierarchy structure (no live values)
        /// </summary>
        [HttpGet]
        public IActionResult GetHierarchy()
        {
            try
            {
                var config = _opcUaService.GetHierarchyConfig();

                var response = new ApiResponse<HierarchyConfig>
                {
                    Success = true,
                    Message = "Hierarchy configuration retrieved",
                    Data = config
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting hierarchy");

                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message,
                    Data = null
                });
            }
        }

        /// <summary>
        /// Get hierarchy with live OPC UA values
        /// </summary>
        [HttpGet("with-values")]
        public async Task<IActionResult> GetHierarchyWithValues()
        {
            try
            {
                var snapshot = await _opcUaService.GetHierarchySnapshotAsync();

                return Ok(new ApiResponse<HierarchyDto>
                {
                    Success = true,
                    Message = "Hierarchy snapshot retrieved",
                    Data = snapshot
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting hierarchy snapshot");

                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message,
                    Data = null
                });
            }
        }
    }
}
