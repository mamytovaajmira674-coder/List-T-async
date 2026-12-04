using System;
using System.IO;
using System.Text.Json;
using System.Collections.Generic;

// Наше собственное исключение для "талона не существует"
public class TicketNotFoundException : Exception
{
    public TicketNotFoundException(int ticket) 
        : base($"Талона {ticket} нет в очереди")
    {
    }
}

// Исключение для "очередь пуста"
public class QueueEmptyException : Exception
{
    public QueueEmptyException() : base("Очередь пуста — вызывать некого") { }
}

public class Registratura
{
    // Список теперь приватный (_queue), снаружи его никто не увидит
    private List<Patient> _queue = new List<Patient>();
    private int _lastTicket = 0;
    
    // Кто сейчас в кабинете (для табло)
    public Patient? InRoom { get; private set; } = null;

    public int Count()
    {
        return _queue.Count;
    }

    // Добавить обычного
    public Patient AddPatient(string name, string? phone)
    {
        _lastTicket++;
        var p = new Patient { Ticket = _lastTicket, Name = name, Phone = phone, IsPriority = false };
        _queue.Add(p);
        return p;
    }

    // Добавить льготника (без очереди)
    public Patient AddPriority(string name, string? phone)
    {
        _lastTicket++;
        var p = new Patient { Ticket = _lastTicket, Name = name, Phone = phone, IsPriority = true };
        
        int firstNormal = _queue.FindIndex(x => !x.IsPriority);
        if (firstNormal == -1)
            _queue.Add(p);
        else
            _queue.Insert(firstNormal, p);
            
        return p;
    }

    // Узнать позицию (бросает исключение, если нет)
    public int GetPosition(int ticket)
    {
        int index = _queue.FindIndex(p => p.Ticket == ticket);
        if (index == -1)
        {
            throw new TicketNotFoundException(ticket); // Бросаем ошибку!
        }
        return index;
    }

    // Уйти из очереди (бросает исключение, если нет)
    public void RemovePatient(int ticket)
    {
        int index = GetPosition(ticket); // переиспользуем поиск
        _queue.RemoveAt(index);
    }

    // Вызвать следующего (бросает исключение, если пусто)
    public void CallNext()
    {
        if (_queue.Count == 0)
        {
            throw new QueueEmptyException(); // Бросаем ошибку!
        }
        InRoom = _queue[0];
        _queue.RemoveAt(0);
    }

    // Получить следующего (для табло), не удаляя из очереди
    public Patient? GetNext()
    {
        if (_queue.Count == 0) return null;
        return _queue[0];
    }

        // === СВОЕ УЛУЧШЕНИЕ: СОХРАНЕНИЕ В ФАЙЛ ===
    
    // Сохранить очередь в файл
    public void SaveToFile()
    {
        string json = JsonSerializer.Serialize(_queue);
        File.WriteAllText("queue.json", json);
    }

    // Загрузить очередь из файла
    public void LoadFromFile()
    {
        if (File.Exists("queue.json"))
        {
            string json = File.ReadAllText("queue.json");
            var loadedQueue = JsonSerializer.Deserialize<List<Patient>>(json);
            
            if (loadedQueue != null)
            {
                _queue = loadedQueue;
                
                // Восстанавливаем номер последнего талона, чтобы новые не повторялись
                if (_queue.Count > 0)
                {
                    _lastTicket = _queue.Max(p => p.Ticket);
                }
            }
        }
    }
}