using Google.GenAI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;

var config = new ConfigurationBuilder().AddUserSecrets<Program>().Build();

string apiKey = config["Gemini:ApiKey"] ??
    throw new InvalidOperationException("Gemini API key is not configured.");

IChatClient chat = new Client(apiKey: apiKey)
    .AsIChatClient("gemini-2.5-flash");

const string instructions = """
    Voce é um assistente útil.
    Deve responder em português.
    As respostas devem ser em poucos parágrafos, objetivas e claras.
    Nao utilize Markdown, HTML ou qualquer outro tipo de formatação.
    Se não souber a resposta, diga "Desculpe, não sei a resposta para isso.".
    Explique como um professor ensinando um aluno iniciante.
    Utilize uma analogia do cotidiano e apresente um exemplo prático.
    """;

var options = new ChatOptions
{
    //MaxOutputTokens = 1300,
    Temperature = 0.8f
};

List<ChatMessage> conversationHistory = [];
bool firstTurn = true;

while (true)
{
    Console.WriteLine("Enter your message (or type 'exit' to quit):");
    string? userInput = Console.ReadLine();

    if (string.IsNullOrEmpty(userInput) ||
        userInput.Equals("exit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    string content = firstTurn
        ? $"{instructions}\n\nPergunta do usuário: {userInput}"
        : userInput;
    firstTurn = false;

    conversationHistory.Add(new ChatMessage(ChatRole.User, content));

    List<ChatResponseUpdate> updates = [];

    await foreach (var update in chat.GetStreamingResponseAsync(conversationHistory, options))
    {
        Console.Write(update.Text);
        updates.Add(update);
    }

    Console.WriteLine();

    ChatResponse finalResponse = updates.ToChatResponse();
    conversationHistory.AddMessages(finalResponse);

    Console.WriteLine(
        $"[tokens de entrada: {finalResponse.Usage?.InputTokenCount} | " +
        $"mensagens no histórico: {conversationHistory.Count}]");
}