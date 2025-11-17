using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OpenSearch.Client;

namespace WebEcommerse.Controllers
{
  [Route("api/[controller]")]
  [ApiController]
  public class SearchController : ControllerBase
  {
    private readonly IOpenSearchClient _client;

    public SearchController(IOpenSearchClient client)
    {
      _client = client;
    }

    [HttpGet("test")]
    public async Task<IActionResult> Test()
    {
      var response = await _client.PingAsync();
      return Ok(response.IsValid ? "Connected to OpenSearch!" : "Failed to connect");
    }

    [HttpGet("sample")]
    public async Task<IActionResult> GetSampleRecord()
    {
      var response = await _client.SearchAsync<dynamic>(s => s
          .Index("opensearch_dashboards_sample_data_ecommerce")
          .Size(1)
          .Query(q => q.MatchAll())
      );

      if (!response.IsValid)
        return BadRequest(response.OriginalException?.Message);

      return Ok(response.Hits.Select(h => h.Source));
    }
  }
}
