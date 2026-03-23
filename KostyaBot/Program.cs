using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

Console.Write("Введите API ключ (токен) бота: ");
var token = Console.ReadLine();

if (string.IsNullOrWhiteSpace(token))
{
    Console.WriteLine("Токен не может быть пустым. Нажмите Enter для выхода.");
    Console.ReadLine();
    return;
}

var botClient = new TelegramBotClient(token);

using var cts = new CancellationTokenSource();

var receiverOptions = new ReceiverOptions
{
    AllowedUpdates = Array.Empty<UpdateType>() // получать все типы обновлений
};

botClient.StartReceiving(
    HandleUpdateAsync,
    HandleErrorAsync,
    receiverOptions,
    cancellationToken: cts.Token);

var me = await botClient.GetMeAsync();
Console.WriteLine($"Бот запущен: @{me.Username}");
Console.WriteLine("Нажмите Enter для остановки бота...");
Console.ReadLine();

cts.Cancel();

// Обработка входящих сообщений
static async Task HandleUpdateAsync(ITelegramBotClient bot, Update update, CancellationToken cancellationToken)
{
    if (update.Type != UpdateType.Message || update.Message is null)
        return;

    var message = update.Message;
    var chatId = message.Chat.Id;
    var text = message.Text;

    if (string.IsNullOrWhiteSpace(text))
    {
        await bot.SendTextMessageAsync(chatId, "Отправьте математическое выражение, например: 2+2, 10 - 3, 5*6, 8/2", cancellationToken: cancellationToken);
        return;
    }

    var result = TryCalculate(text, out var value, out var error);

    if (!result)
    {
        await bot.SendTextMessageAsync(chatId, $"Ошибка: {error}\nПример: 2+2, 10 - 3, 5*6, 8/2", cancellationToken: cancellationToken);
    }
    else
    {
        await bot.SendTextMessageAsync(chatId, $"{text.Trim()} = {value}", cancellationToken: cancellationToken);
    }
}

// Обработка ошибок
static Task HandleErrorAsync(ITelegramBotClient bot, Exception exception, CancellationToken cancellationToken)
{
    var errorMessage = exception switch
    {
        ApiRequestException apiRequestException => $"Telegram API Error:\n[{apiRequestException.ErrorCode}]\n{apiRequestException.Message}",
        _ => exception.ToString()
    };

    Console.WriteLine(errorMessage);
    return Task.CompletedTask;
}

// Простейший калькулятор: a (+-*/) b
static bool TryCalculate(string input, out double result, out string error)
{
    result = 0;
    error = string.Empty;

    // Уберём пробелы
    input = input.Replace(" ", "");

    if (string.IsNullOrWhiteSpace(input))
    {
        error = "Пустое выражение";
        return false;
    }

    char[] ops = { '+', '-', '*', '/' };

    int opIndex = -1;
    char op = '\0';

    // Ищем первый оператор (очень простая логика, без скобок и унарного минуса)
    for (int i = 0; i < input.Length; i++)
    {
        if (ops.Contains(input[i]))
        {
            opIndex = i;
            op = input[i];
            break;
        }
    }

    if (opIndex <= 0 || opIndex >= input.Length - 1)
    {
        error = "Не удалось распознать операцию. Используйте формат: число оператор число (например, 2+2)";
        return false;
    }

    var leftPart = input[..opIndex];
    var rightPart = input[(opIndex + 1)..];

    if (!double.TryParse(leftPart, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var a))
    {
        error = $"Не удалось прочитать первое число: '{leftPart}'";
        return false;
    }

    if (!double.TryParse(rightPart, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var b))
    {
        error = $"Не удалось прочитать второе число: '{rightPart}'";
        return false;
    }

    switch (op)
    {
        case '+':
            result = a + b;
            break;
        case '-':
            result = a - b;
            break;
        case '*':
            result = a * b;
            break;
        case '/':
            if (b == 0)
            {
                error = "Деление на ноль запрещено";
                return false;
            }
            result = a / b;
            break;
        default:
            error = "Неизвестная операция";
            return false;
    }

    return true;
}
