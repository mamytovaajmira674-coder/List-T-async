using System;

var registratura = new Registratura();

registratura.LoadFromFile(); // Загружаем очередь, если файл существует

// =====================================================================
// ЗАДАНИЕ "ШАГ 2: ОЧЕРЕДЬ В ОТДЕЛЬНОМ КЛАССЕ"
// Мы создали класс Registratura, куда перенесли весь List<Patient>.
// =====================================================================

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1 - встать   2 - без очереди   3 - где я   4 - уйти   5 - вызвать   6 - табло   0 - выход");
    Console.Write("> ");
    string? command = Console.ReadLine();

    if (command == null || command == "0")
    {
        break;
    }

    // =================================================================
    // ЗАДАНИЕ "ОШИБКИ: ИСКЛЮЧЕНИЯ" (TRY-CATCH-FINALLY)
    // Оборачиваем все команды в try, чтобы ловить ошибки.
    // =================================================================
    try
    {
        // [МИНИМУМ: КОМАНДА "ВСТАТЬ В ОЧЕРЕДЬ"]
        if (command == "1")
        {
            // [МИНИМУМ: Спрашивать телефон. Enter = пропустить]
            Console.Write("Имя: ");
            string name = Console.ReadLine() ?? "";
            Console.Write("Телефон (Enter — пропустить): ");
            string? phone = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(phone)) phone = null;

            Patient p = registratura.AddPatient(name, phone);
            int pos = registratura.GetPosition(p.Ticket);
            Console.WriteLine($"Ваш талон: {p.Ticket}. Перед вами {pos} чел.");
        }
        
        // [МИНИМУМ: КОМАНДА "БЕЗ ОЧЕРЕДИ"]
        else if (command == "2")
        {
            Console.Write("Имя: ");
            string name = Console.ReadLine() ?? "";
            Console.Write("Телефон (Enter — пропустить): ");
            string? phone = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(phone)) phone = null;

            Patient p = registratura.AddPriority(name, phone);
            Console.WriteLine($"Талон {p.Ticket} поставлен без очереди.");
        }
        
        // [МИНИМУМ: КОМАНДА "ГДЕ Я В ОЧЕРЕДИ"]
        else if (command == "3")
        {
            Console.Write("Номер талона: ");
            // Здесь используем int.Parse, чтобы при вводе буквы сработал catch (FormatException)
            //int ticket = int.Parse(Console.ReadLine() ?? "");
            string? input = Console.ReadLine();
            if ( int.TryParse(input, out int ticket))
            {
                int position = registratura.GetPosition(ticket); 
            Console.WriteLine($"Перед вами {position} чел.");
            }
            // Если талона нет, метод GetPosition бросит TicketNotFoundException
            else
            {
                Console.WriteLine("Номер талона пишется цифрами, например 15");
            }
        }
        
        // [МИНИМУМ: КОМАНДА "УЙТИ ИЗ ОЧЕРЕДИ"]
        else if (command == "4")
        {
            Console.Write("Номер талона: ");
            //int ticket = int.Parse(Console.ReadLine() ?? "");
            string? input = Console.ReadLine();
            if ( int.TryParse(input, out int ticket))
            
            registratura.RemovePatient(ticket);
            Console.WriteLine($"Талон {ticket} удалён из очереди.");
        }
        
        // [МИНИМУМ: КОМАНДА "ВЫЗВАТЬ СЛЕДУЮЩЕГО"]
        else if (command == "5")
        {
            // Если очередь пуста, метод CallNext бросит QueueEmptyException
            registratura.CallNext();
            Patient? room = registratura.InRoom;
            Console.WriteLine($"Талон {room?.Ticket}, {room?.Name}, пройдите в кабинет");
        }
        
        // [МИНИМУМ: ТАБЛО (в кабинете и следующий)]
        else if (command == "6")
        {
            Console.WriteLine("=== ТАБЛО ===");
            Patient? room = registratura.InRoom;
            Patient? next = registratura.GetNext();

            Console.WriteLine(room is null ? "В кабинете: —" : $"В кабинете: талон {room.Ticket} {room.Name}");
            Console.WriteLine(next is null ? "Следующий: —" : $"Следующий: талон {next.Ticket} {next.Name}");
        }
        else
        {
            Console.WriteLine("Нет такой команды");
        }
    }
    // [ЗАДАНИЕ: CATCH БЕЗ EX] - переменная не нужна, пишем свой текст
    catch (FormatException) 
    {
        Console.WriteLine("Номер талона пишется цифрами, например 15");
    }
//чтобы ловить огромные числа  и чтобы программа не упала 
    catch (OverflowException)
    {
        Console.WriteLine("Слишком большое число. Введите номер талона поменьше.");
    }
    // [ЗАДАНИЕ: CATCH С EX] - используем ex.Message из нашего исключения
    catch (TicketNotFoundException ex) 
    {
        Console.WriteLine(ex.Message);
    }
    catch (QueueEmptyException ex) 
    {
        Console.WriteLine(ex.Message);
    }

//ЗАДАНИЕ: ШАГ 4. ПОСЛЕДНЯЯ ЛИНИЯ ОБОРОНЫ]
    // Этот catch стоит САМЫМ ПОСЛЕДНИМ. Он ловит любые ошибки, 
    // о которых мы не подумали (которые не поймали catch выше).
    // Если поставить его первым, компилятор выдаст ошибку CS0160.

    catch (Exception  )
    {
        Console.WriteLine("Произошла непредвиденная ошибка. Пожалуйста, обратитесь к администратору.");
    }
    // [ЗАДАНИЕ: FINALLY] - выполняется после каждой команды, даже после ошибки
    finally 
    {
        registratura.SaveToFile(); // Сохраняем очередь в файл после каждой команды
        Console.WriteLine($"[табло] в очереди {registratura.Count()} чел.");
    }
}