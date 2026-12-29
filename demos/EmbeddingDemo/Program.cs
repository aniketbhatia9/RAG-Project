using System.Numerics.Tensors;
using Google.GenAI;
using Microsoft.Extensions.AI;

// The key comes from an environment variable, so it never ends up in the code or on GitHub.
var apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.Error.WriteLine("Set the GEMINI_API_KEY environment variable first.");
    return 1;
}

// IEmbeddingGenerator is Microsoft's common interface. To change provider
// (Azure OpenAI, Ollama), only this line and the text prefixes below should change.
using var client = new Client(apiKey: apiKey);
IEmbeddingGenerator<string, Embedding<float>> embedder =
    client.Models.AsIEmbeddingGenerator("gemini-embedding-2", 768);

const string policy = "Employees may work from home up to 2 days a week.";
string[] questions =
[
    "Can I do my job remotely?",
    "How many days of sick leave do I get?",
    "What is the capital of France?"
];

// This model expects a short prefix that says whether the text is a document or a question.
var policyVector = await embedder.GenerateVectorAsync($"title: none | text: {policy}");

Console.WriteLine($"Policy: {policy}");
Console.WriteLine($"Vector length: {policyVector.Length}");
Console.WriteLine($"First 5 numbers: {string.Join(", ", policyVector.ToArray().Take(5).Select(n => n.ToString("F4")))}");
Console.WriteLine();
Console.WriteLine("Similarity to the policy (higher = closer in meaning):");

foreach (var question in questions)
{
    var questionVector = await embedder.GenerateVectorAsync($"task: search result | query: {question}");
    var score = TensorPrimitives.CosineSimilarity(policyVector.Span, questionVector.Span);
    Console.WriteLine($"  {score:F3}  {question}");
}

return 0;
