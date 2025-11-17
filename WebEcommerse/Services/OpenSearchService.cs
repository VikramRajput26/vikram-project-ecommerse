using OpenSearch.Client;
using WebEcommerse.Models;

namespace WebEcommerse.Services
{
  public class OpenSearchService
  {
    private readonly IOpenSearchClient _client;
    private readonly string _indexName;


    public OpenSearchService(IOpenSearchClient client, IConfiguration config)
    {
      _client = client;
      _indexName = config["OpenSearch:DefaultIndex"] ?? "products";
    }

    public async Task EnsureIndexAsync()
    {
      var exists = await _client.Indices.ExistsAsync(_indexName);
      if (exists.Exists) return;


      var createResp = await _client.Indices.CreateAsync(_indexName, c => c
      .Settings(s => s
      .Analysis(a => a
      .TokenFilters(tf => tf
      .EdgeNGram("edge_ngram_filter", eg => eg.MinGram(2).MaxGram(20))
      )
      .Analyzers(an => an
      .Custom("autocomplete_analyzer", ca => ca.Tokenizer("standard").Filters("lowercase", "edge_ngram_filter"))
      )
      )
      )
      .Map<Product>(m => m
      .AutoMap()
      .Properties(ps => ps
      .Text(t => t.Name(p => p.Title).Analyzer("standard").Fields(f => f.Text(tt => tt.Name("suggest").Analyzer("autocomplete_analyzer"))))
      .Text(t => t.Name(p => p.Description))
      .Keyword(k => k.Name(p => p.Category))
      .Keyword(k => k.Name(p => p.Brand))
      .Number(n => n.Name(p => p.Price).Type(NumberType.Double))
      .Number(n => n.Name(p => p.Rating).Type(NumberType.Float))
      )
      )
      );


      if (!createResp.IsValid)
      {
        throw new Exception($"Failed to create index: {createResp.ServerError}");
      }
    }
    public async Task IndexProductAsync(Product product)
    {
      var resp = await _client.IndexAsync(product, i => i.Index(_indexName).Id(product.ProductId));
      if (!resp.IsValid)
      {
        throw new Exception($"Indexing failed: {resp.ServerError}");
      }
    }
    public async Task<IEnumerable<Product>> SearchAsync(string query, string? category = null, string? brand = null, decimal? minPrice = null, decimal? maxPrice = null, string sort = "relevance")
    {
      var searchResp = await _client.SearchAsync<Product>(s => s
      .Index(_indexName)
      .Query(q => q
      .Bool(b => b
      .Must(mu => mu
      .MultiMatch(mm => mm
      .Fields(f => f
      .Field(p => p.Title)
      .Field(p => p.Description)
      )
      .Query(query)
      .Fuzziness(Fuzziness.Auto)
      )
      )
      .Filter(f =>
      {
        QueryContainer qc = null;
        if (!string.IsNullOrEmpty(category)) qc &= new TermQuery { Field = "category", Value = category };
        if (!string.IsNullOrEmpty(brand)) qc &= new TermQuery { Field = "brand", Value = brand };
        if (minPrice != null || maxPrice != null)
        {
          qc &= new NumericRangeQuery { Field = "price", GreaterThanOrEqualTo = (double?)minPrice, LessThanOrEqualTo = (double?)maxPrice };
        }
         return qc;
       })))
            .Sort(st =>
            {
              return sort switch
              {
                "price_low" => st.Ascending(p => p.Price),
                "price_high" => st.Descending(p => p.Price),
                "rating" => st.Descending(p => p.Rating),
                _ => st
              };
            })
            );


      return searchResp.Documents;
    }
    public async Task<IEnumerable<Product>> SuggestAsync(string prefix, int size = 5)
    {
      var resp = await _client.SearchAsync<Product>(s => s
      .Index(_indexName)
      .Size(size)
      .Query(q => q
      .MatchPhrasePrefix(m => m
      .Field("title.suggest")
      .Query(prefix)
      )
      )
      );


      return resp.Documents;
    }
  }
}
