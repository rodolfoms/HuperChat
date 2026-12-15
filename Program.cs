using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OllamaSharp;

string ollamaUrl = "http://localhost:11434";
string model = "llama3.1:latest";

var handler = new HttpClientHandler();
var httpClient = new HttpClient(handler)
{
    BaseAddress = new Uri(ollamaUrl),
    Timeout = TimeSpan.FromMinutes(5)
};

IChatClient chat = new OllamaApiClient(httpClient, model);

const string instructions = """
    Voce é um assistente útil.
    Deve responder em português.
    As respostas devem ser em poucos parágrafos, objetivas e claras.
    Nao utilize Markdown, HTML ou qualquer outro tipo de formatação.instructions
    Se não souber a resposta, diga "Desculpe, não sei a resposta para isso.".
    Explique como um professor ensinando um aluno iniciante.
    Utilize uma analogia do cotidiano e apresente um exemplo prático.
    """;

var options = new ChatOptions
{
    MaxOutputTokens = 300,
    Temperature = 0.3f
};

List<ChatMessage> conversationHistory =
[
    new ChatMessage(ChatRole.System, instructions)
];

//IChatReducer reducer = new MessageCountingChatReducer(targetCount: 3);

while (true)
{
    Console.WriteLine("Enter your message (or type 'exit' to quit):");
    string? userInput = Console.ReadLine();

    if (string.IsNullOrEmpty(userInput) ||
        userInput.Equals("exit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    conversationHistory.Add(new ChatMessage(ChatRole.User, userInput));

    //conversationHistory = [.. await MessageCountingChatReducer.ReduceAsync(conversationHistory, CancellationToken.None)];

    List<ChatResponseUpdate> updates = [];

    await foreach (var update in chat.GetStreamingResponseAsync(conversationHistory, options))
    {
        Console.Write(update.Text);
        updates.Add(update);
    }

    Console.WriteLine();

    ChatResponse fullResponse = updates.ToChatResponse();

    conversationHistory.AddMessages(fullResponse);

    Console.WriteLine(
        $"\n[tokens de entrada: {fullResponse.Usage?.InputTokenCount} | " +
        $"mensagens no histórico: {conversationHistory.Count}]\n\n\n");
}