

public class Archive
{
    public async Task<string> GetCardNumberAsync(string pin)
    {
        Clock.Log("Архив: ищу медкарту...");
        await Task.Delay(2000);   // поиск в архиве идёт 2 секунды
        Clock.Log("Архив: медкарта найдена");
        return "МК-" + pin.Substring(9);   // номер карты: МК- и последние 5 цифр ПИН
    }
}