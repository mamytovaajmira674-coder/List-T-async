using System;
using System.Linq;
using System.Threading.Tasks;
using System.IO;
using System.Text.Json;
using System.Collections.Generic;

public class TicketNotFoundException : Exception
{
    public TicketNotFoundException(int ticket) 
        : base($"Талона {ticket} нет в очереди")
    {
    }
}

public class InvalidPinException : Exception
{
    public InvalidPinException(string pin) 
        : base($"Неверный формат ПИН: {pin}. ПИН должен состоять ровно из 14 цифр.")
    {
    }
}

public class QueueEmptyException : Exception
{
    public QueueEmptyException() : base("Очередь пуста — вызывать некого") { }
}

public class Registratura
{
    private List<Patient> _queue = new List<Patient>();
    private int _lastTicket = 0;
    
    public Patient? InRoom { get; private set; } = null;

    // [УЛУЧШЕНИЕ 2: СТАТИСТИКА ДНЯ]
    // Счётчики событий за день. Используем private set, чтобы внешний код (Program.cs)
    // мог только читать эти цифры, но не мог случайно их изменить или обнулить.
    public int ServedCount { get; private set; } = 0;   // Сколько пациентов вызвали в кабинет
    public int LeftCount { get; private set; } = 0;     // Сколько ушло из очереди без приёма
    public int NoPolicyCount { get; private set; } = 0; // Сколько отсеялось из-за отсутствия полиса ОМС

    private GosReestr _gosReestr;
    private Foms _foms;
    private Archive _archive;

    public Registratura(GosReestr gosReestr, Foms foms, Archive archive)
    {
        _gosReestr = gosReestr;
        _foms = foms;
        _archive = archive;
    }

    public int Count()
    {
        return _queue.Count;
    }

    public async Task<Patient> RegisterAsync(string pin, string? phone)
    {
        // Проверяем, что ПИН состоит ровно из 14 цифр
        if (pin.Length != 14 || !pin.All(c => char.IsDigit(c)))
        {
            throw new InvalidPinException(pin);
        }

        // Запускаем три независимых запроса к внешним сервисам одновременно (параллельно),
        // чтобы не ждать каждый по очереди (экономим время: 2 сек вместо 4.5 сек)
        Task<Citizen?> citizenTask = _gosReestr.FindAsync(pin);
        Task<bool> policyTask = _foms.HasPolicyAsync(pin);
        Task<string> medCardTask = _archive.GetCardNumberAsync(pin);

        // Ждём, пока завершатся все три задачи
        await Task.WhenAll(citizenTask, policyTask, medCardTask);

        Citizen? citizen = await citizenTask;
        bool hasPolicy = await policyTask;
        string medCard = await medCardTask;

        if (citizen == null)
        {
            throw new InvalidOperationException("Гражданин с таким ПИН не найден.");
        }

        if (!hasPolicy)
        {
            // [УЛУЧШЕНИЕ 2: СТАТИСТИКА ДНЯ] Увеличиваем счётчик отказов из-за отсутствия полиса
            NoPolicyCount++;
            throw new Exception("У вас нет полиса ОМС. Регистрация невозможна.");
        }

        Patient p = AddPatient(citizen.Name, phone);
        p.Pin = citizen.Pin;
        p.OmsPolicy = "ОМС-" + pin.Substring(10);
        p.MedCardNumber = medCard;

        Clock.Log($"Готово: {citizen.Name}, полис: {hasPolicy}, карта: {medCard}");

        return p;
    }

    public Patient AddPatient(string name, string? phone)
    {
        _lastTicket++;
        var p = new Patient { Ticket = _lastTicket, Name = name, Phone = phone, IsPriority = false };
        _queue.Add(p);
        return p;
    }

    public Patient AddPriority(string name, string? phone)
    {
        _lastTicket++;
        var p = new Patient { Ticket = _lastTicket, Name = name, Phone = phone, IsPriority = true };
        
        // Ищем первого обычного пациента, чтобы вставить льготника перед ним,
        // но после других льготников (сохраняем порядок прихода среди льготников)
        int firstNormal = _queue.FindIndex(x => !x.IsPriority);
        if (firstNormal == -1)
            _queue.Add(p);
        else
            _queue.Insert(firstNormal, p);
            
        return p;
    }

    public int GetPosition(int ticket)
    {
        int index = _queue.FindIndex(p => p.Ticket == ticket);
        if (index == -1)
        {
            throw new TicketNotFoundException(ticket);
        }
        return index;
    }

    public void RemovePatient(int ticket)
    {
        int index = GetPosition(ticket);
        _queue.RemoveAt(index);
        
        // [УЛУЧШЕНИЕ 2: СТАТИСТИКА ДНЯ] Фиксируем, что пациент ушёл, не дождавшись приёма
        LeftCount++;
    }

    public List<Patient> RemoveWithoutOms()
    {
        var removed = new List<Patient>();

        // Идём с конца списка к началу, чтобы при удалении не сбивались индексы
        // и не возникала ошибка "Collection was modified" (как в foreach)
        for (int i = _queue.Count - 1; i >= 0; i--)
        {
            if (!_queue[i].HasOms)
            {
                removed.Add(_queue[i]);
                _queue.RemoveAt(i);
                LeftCount++; // Обновляем статистику ушедших
            }
        }

        // Разворачиваем список удалённых, чтобы вывести их по порядку очереди
        removed.Reverse();
        return removed;
    }
    // ===================================



    public void CallNext()
    {
        if (_queue.Count == 0)
        {
            throw new QueueEmptyException();
        }
        InRoom = _queue[0];
        _queue.RemoveAt(0);
        
        // [УЛУЧШЕНИЕ 2: СТАТИСТИКА ДНЯ] Фиксируем, что пациента приняли в кабинет
        ServedCount++;
    }

    public Patient? GetNext()
    {
        if (_queue.Count == 0) return null;
        return _queue[0];
    }

    // Метод для поиска объекта пациента по талону (нужен для расчёта времени ожидания в команде "где я")
    public Patient GetPatient(int ticket)
    {
        var patient = _queue.FirstOrDefault(p => p.Ticket == ticket);
        if (patient == null) throw new TicketNotFoundException(ticket);
        return patient;
    }

    // Возвращает весь список очереди для отображения на табло
    public List<Patient> GetQueue()
    {
        return _queue;
    }

    // [УЛУЧШЕНИЕ 3: СОХРАНЕНИЕ ОЧЕРЕДИ]
    // Превращаем список пациентов в текст формата JSON и сохраняем на диск,
    // чтобы очередь не пропала при закрытии или сбое программы.
    public void SaveToFile()
    {
        string json = JsonSerializer.Serialize(_queue);
        File.WriteAllText("queue.json", json);
    }

    // Восстанавливаем очередь при запуске программы
    public void LoadFromFile()
    {
        // Проверяем существование файла, чтобы при первом запуске не упасть с FileNotFoundException
        if (File.Exists("queue.json"))
        {
            string json = File.ReadAllText("queue.json");
            var loadedQueue = JsonSerializer.Deserialize<List<Patient>>(json);
            
            if (loadedQueue != null)
            {
                _queue = loadedQueue;
                
                // Восстанавливаем счётчик талонов, чтобы новые номера не дублировали старые
                if (_queue.Count > 0)
                {
                    _lastTicket = _queue.Max(p => p.Ticket);
                }
            }

            
        }
    }
}
