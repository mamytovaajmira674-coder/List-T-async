using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.IO;
using System.Text.Json;

// Создаем сервисы для проверки граждан (Госреестр, ФОМС, Архив)
var gosReestr = new GosReestr();
var foms = new Foms();
var archive = new Archive();

// Создаем регистратуру и сервис отправки SMS
var registratura = new Registratura(gosReestr, foms, archive);
var sms = new SmsSender();

// [УЛУЧШЕНИЕ 1: СОХРАНЕНИЕ ОЧЕРЕДИ]
// Загружаем очередь из файла queue.json при запуске, чтобы данные не терялись после перезапуска
registratura.LoadFromFile(); 

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1 - встать   2 - без очереди   3 - где я   4 - уйти   5 - вызвать   6 - табло   7 - без полиса   0 - выход");
    Console.Write("> ");
    string? command = Console.ReadLine();

    if (command == null || command == "0")
    {
        break;
    }

    try
    {
        if (command == "1")
        {
            Console.Write("Введите ПИН (14 цифр): ");
            string? pin = Console.ReadLine() ?? "";

            Clock.Restart(); // Запускаем секундомер для замера времени запросов к сервисам
            Console.Write("Телефон (Enter — пропустить): ");
            string? phone = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(phone)) phone = null;

            // [УЛУЧШЕНИЕ 2: ТАБЛО НЕ ЗАВИСАЕТ]
            // Запускаем регистрацию в фоне, но не ставим сразу await, чтобы программа не замирала.
            // Пока задача выполняется (IsCompleted == false), печатаем точки каждые 300 мс.
            Console.Write("Проверяем данные");
            Task<Patient> regTask = registratura.RegisterAsync(pin, phone);

            while (!regTask.IsCompleted)
            {
                Console.Write(".");
                await Task.Delay(300); // Асинхронная пауза: освобождает поток, в отличие от Thread.Sleep
            }
            Console.WriteLine();

            // Получаем результат выполнения задачи (если внутри была ошибка — она выбросится здесь)
            Patient p = await regTask;
            
            int pos = registratura.GetPosition(p.Ticket);
            Console.WriteLine($"Ваш талон: {p.Ticket}. Перед вами {pos} чел.");
        }
        else if (command == "2")
        {
            // Без очереди (льготник)
            Console.Write("Имя: ");
            string name = Console.ReadLine() ?? "";
            Console.Write("Телефон (Enter — пропустить): ");
            string? phone = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(phone)) phone = null;

            Patient p = registratura.AddPriority(name, phone);
            Console.WriteLine($"Талон {p.Ticket} поставлен без очереди (льгота).");
        }
        else if (command == "3")
        {
            // Где я
            Console.Write("Номер талона: ");
            //if (!int.TryParse(...)) Он проверяет, ввёл ли человек цифры. Если ввели буквы («привет»),
            //  он просто пишет «Нужен номер талона» и возвращает в меню.
            if (!int.TryParse(Console.ReadLine(), out int ticket))
            {
                Console.WriteLine("Нужен номер талона (цифры).");
                continue;
            }

            int pos = registratura.GetPosition(ticket);
            var patient = registratura.GetPatient(ticket);
            
            // [УЛУЧШЕНИЕ 3: ВРЕМЯ ОЖИДАНИЯ]
            // Вычисляем разницу между текущим временем и временем постановки в очередь (AddedAt)
            var waitTime = DateTime.Now - patient.AddedAt;
            Console.WriteLine($"Перед вами {pos} чел. Вы ждете уже {waitTime.TotalMinutes:0} мин.");
        }
        else if (command == "4")
        {
            // Уйти из очереди
            Console.Write("Номер талона: ");
            if (!int.TryParse(Console.ReadLine(), out int ticket))
            {
                Console.WriteLine("Нужен номер талона (цифры).");
                continue;
            }

            registratura.RemovePatient(ticket);
            Console.WriteLine($"Талон {ticket} удалён из очереди.");
        }
        else if (command == "5")
        {
            // Вызвать следующего
            registratura.CallNext();
            Patient? room = registratura.InRoom;
            Console.WriteLine($"Талон {room?.Ticket}, {room?.Name}, пройдите в кабинет");

            // [РАЗДЕЛ 6: ОТПРАВКА SMS СЛЕДУЮЩЕМУ В ОЧЕРЕДИ]
            var nextInQueue = registratura.GetNext();
            if (nextInQueue != null)
            {
                try
                {
                    // Ждём завершения через await, чтобы перехватить ArgumentException, если нет телефона
                    await sms.SendAsync(nextInQueue.Phone, "Вы следующий, подойдите к кабинету");
                }
                catch (ArgumentException ex)
                {
                    Console.WriteLine($"SMS не отправлено: {ex.Message}");
                }
            }
        }
        else if (command == "6")
        {
            // Табло
            ShowBoard(registratura.GetQueue(), registratura.InRoom);
        }
        else if (command == "7")
        {
            // [РАЗДЕЛ 6: ИСПРАВЛЕНИЕ БАГА] Отправляем всех без полиса ОМС в платную кассу
            var removed = registratura.RemoveWithoutOms();
            if (removed.Count == 0)
            {
                Console.WriteLine("В очереди нет пациентов без полиса ОМС.");
            }
            else
            {
                foreach (var p in removed)
                {
                    Console.WriteLine($"Талон {p.Ticket}, {p.Name}: полиса ОМС нет, пройдите в платную кассу");
                }
            }
        }
        else
        {
            Console.WriteLine("Нет такой команды");
        }
    }
    catch (FormatException)
    {
        Console.WriteLine("Номер талона пишется цифрами, например 15");
    }
    catch (OverflowException)
    {
        Console.WriteLine("Слишком большое число. Введите номер талона поменьше.");
    }
    catch (Exception ex) when (ex.Message == "Гражданин с таким ПИН не найден." || ex.Message == "У вас нет полиса ОМС. Регистрация невозможна.")
    {
        Console.WriteLine(ex.Message);
    }
    catch (TicketNotFoundException ex)
    {
        Console.WriteLine(ex.Message);
    }
    catch (QueueEmptyException ex)
    {
        Console.WriteLine(ex.Message);
    }
    catch (InvalidPinException ex)
    {
        // Ловим исключение, если ПИН состоит не из 14 цифр или содержит буквы
        Console.WriteLine(ex.Message);
    }
    catch (Exception)
    {
        Console.WriteLine("Произошла непредвиденная ошибка. Пожалуйста, обратитесь к администратору.");
    }
    finally
    {
        // Блок finally срабатывает всегда (и после успеха, и после любой ошибки).
        // Сохраняем актуальную очередь в файл после каждого действия и обновляем табло.
        registratura.SaveToFile(); 
        Console.WriteLine($"[табло] в очереди {registratura.Count()} чел.");
    }
}

void ShowBoard(List<Patient> q, Patient? room)
{
    Console.WriteLine("=== ТАБЛО ===");
    
    if (room is null)
    {
        Console.WriteLine("В кабинете: —");
    }
    else
    {
        // [УЛУЧШЕНИЕ 3: ВРЕМЯ ОЖИДАНИЯ] Показываем, сколько минут пациент уже находится в системе
        var waitTime = DateTime.Now - room.AddedAt;
        Console.WriteLine($"В кабинете: талон {room.Ticket} {room.Name} (в системе {waitTime.TotalMinutes:0} мин.)");
    }

    if (q.Count == 0)
    {
        Console.WriteLine("Следующий: —");
    }
    else
    {
        var next = q[0];
        // [УЛУЧШЕНИЕ 3: ВРЕМЯ ОЖИДАНИЯ] Показываем, сколько минут ждёт следующий по очереди
        var waitTime = DateTime.Now - next.AddedAt;
        Console.WriteLine($"Следующий: талон {next.Ticket} {next.Name} (ждет {waitTime.TotalMinutes:0} мин.)");
    }

    Console.WriteLine($"Всего в очереди: {q.Count}");

    // [УЛУЧШЕНИЕ 4: СТАТИСТИКА ДНЯ]
    // Выводим счётчики из класса Registratura (сколько приняли, сколько ушло, сколько без полиса)
    Console.WriteLine($"[Статистика дня] Обслужено: {registratura.ServedCount} | Ушли: {registratura.LeftCount} | Без полиса: {registratura.NoPolicyCount}");
}

// [РАЗДЕЛ 6: ИСПРАВЛЕНИЕ БАГА С SMS]
// Используем async Task вместо async void, чтобы исключения внутри метода
// корректно перехватывались в блоке try-catch при вызове через await.
class SmsSender
{
    public async Task SendAsync(string? phone, string text)
    {
        await Task.Delay(1000); // Имитация отправки через SMS-шлюз (1 секунда)

        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new ArgumentException("Не указан номер телефона");
        }

        Console.WriteLine($"[SMS на {phone}]: {text}");
    }
}
