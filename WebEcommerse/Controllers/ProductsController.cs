using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebEcommerse.Models;
using WebEcommerse.Services;

namespace WebEcommerse.Controllers
{
  [Route("api/[controller]")]
  [ApiController]
  public class ProductsController : ControllerBase
  {
    private readonly OpenSearchService _osService;


    public ProductsController(OpenSearchService osService)
    {
      _osService = osService;
    }


    [HttpPost]
    [HttpGet("addData")]
    public async Task<IActionResult> Add(Product model)
    {
      await _osService.IndexProductAsync(model);
      return Ok(new { success = true, id = model.ProductId });
    }


    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string q, [FromQuery] string? category, [FromQuery] string? brand, [FromQuery] decimal? minPrice, [FromQuery] decimal? maxPrice, [FromQuery] string sort = "relevance")
    {
      var results = await _osService.SearchAsync(q, category, brand, minPrice, maxPrice, sort);
      return Ok(results);
    }


    [HttpGet("suggest")]
    public async Task<IActionResult> Suggest([FromQuery] string prefix)
    {
      var results = await _osService.SuggestAsync(prefix);
      return Ok(results);
    }


    [HttpPost("seed")]
    public async Task<IActionResult> Seed()
    {
      var samples = new List<Product>
      {
      new Product { Title = "Apple iPhone 15", Description = "128GB, Black", Category = "Mobiles", Brand = "Apple", Price = 79999, Rating = 4.8f },
      new Product { Title = "Samsung Galaxy S24", Description = "256GB, Phantom Black", Category = "Mobiles", Brand = "Samsung", Price = 69999, Rating = 4.6f },
      new Product { Title = "Dell XPS 13", Description = "13-inch, 16GB RAM", Category = "Laptops", Brand = "Dell", Price = 119999, Rating = 4.7f },
      new Product { Title = "Sony WH-1000XM5", Description = "Noise Cancelling Headphones", Category = "Audio", Brand = "Sony", Price = 27999, Rating = 4.9f }
      };


      foreach (var p in samples) await _osService.IndexProductAsync(p);
      return Ok(new { seeded = samples.Count });
    }
  }
}
