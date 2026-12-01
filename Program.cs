using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;

var config = new ConfigurationBuilder().AddUserSecrets<Program>().Build();

string apiKey = config["Gemini:ApiKey"] ??
    throw new InvalidOperationException("Gemini API key is not configured.");

IChatClient chat = new Client(apiKey: apiKey, 
        httpOptions: new HttpOptions { ApiVersion = "v1beta" })
    .AsIChatClient("gemini-2.5-flash");

var systemMessage = """
    Voce é um assistente útil. 
    Deve responder em português.
    As respostas devem em poucos paragrafos, objetivas e claras.
    Nao utilize Markdown, HTML ou qualquer outro tipo de formatação.
    Se não souber a resposta, diga "Desculpe, não sei a resposta para isso.".
""";

var options = new ChatOptions
{
    MaxOutputTokens = 300,
    Temperature = 0.8f,
    Instructions = """
        Explique como um professor ensinando um aluno iniciante.
        Utilize uma analogia do cotidiano e apresente um exemplo pratico.
    """
};


// 1 - A lista principal do histórico deve ser de ChatMessage (mensagens completas)
List<ChatMessage> conversationHistory = [
        new ChatMessage(ChatRole.System, systemMessage) 
    ];

while (true)
{
    Console.WriteLine("Enter your message (or type 'exit' to quit):");
    string? userInput = Console.ReadLine();

    if (string.IsNullOrEmpty(userInput) ||
        userInput.Equals("exit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    // 2 - Adiciona a mensagem completa do usuário ao histórico
    conversationHistory.Add(new ChatMessage(ChatRole.User, userInput));

    // 3 - Cria uma lista temporária para acumular os pedaços (chunks) do streaming atual
    List<ChatResponseUpdate> updates = [];

    // 4 - Envia o histórico COMPLETO (conversationHistory) para manter o contexto da conversa
    await foreach (var update in chat.GetStreamingResponseAsync(conversationHistory, options))
    {
        Console.Write(update.Text);

        // 5 - Adiciona o chunk atual na lista temporária 'updates'
        updates.Add(update);
    }

    Console.WriteLine();

    // 6 - Converte os chunks acumulados em uma ChatMessage completa e salva no histórico principal
    ChatResponse finalResponse = updates.ToChatResponse();

    // 7 - A resposta do modelo entra no histórico principal como uma mensagem completa
    conversationHistory.AddMessages(finalResponse);

    // 8 - Exibe a resposta final do modelo
    Console.WriteLine(
        $"[tokens de entrada: {finalResponse.Usage?.InputTokenCount}|" +
        $"mensagens no historico: {conversationHistory.Count}]");
}