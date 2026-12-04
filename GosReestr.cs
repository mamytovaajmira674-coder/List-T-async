
 
 public class GosReestr
{
    // тестовые данные: вымышленные люди и ПИН
    private List<Citizen> _citizens = new List<Citizen>
    {
        new Citizen { Pin = "21203199850123", Name = "Айбек Асанов", BirthDate = new DateOnly(1998, 3, 12) },
        new Citizen { Pin = "12507200350456", Name = "Нургуль Токтосунова", BirthDate = new DateOnly(2003, 7, 25) },
        new Citizen { Pin = "20211198500789", Name = "Бакыт Жумабаев", BirthDate = new DateOnly(1985, 11, 2) },
        new Citizen { Pin = "13001200150321", Name = "Айпери Садыкова", BirthDate = new DateOnly(2001, 1, 30) },
        new Citizen { Pin = "21409200650654", Name = "Тимур Ким", BirthDate = new DateOnly(2006, 9, 14) },
    };

    public async Task<Citizen?> FindAsync(string pin)
    {
        Clock.Log("Госреестр: запрос...");
        await Task.Delay(1500);   // запрос через Тундук идёт 1,5 секунды
        if (pin == "20101200000000")
        {
            throw new GosReestrUnavailableException();   // тестовый ПИН: госреестр не отвечает
        }
        Clock.Log("Госреестр: ответ получен");
        return _citizens.FirstOrDefault(c => c.Pin == pin);
    }
}