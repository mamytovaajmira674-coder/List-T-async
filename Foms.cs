 
 
 public class Foms
{
    // тестовые данные: у этих людей нет полиса ОМС
    private List<string> _withoutPolicy = new List<string> { "12507200350456", "20211198500789" };

    public async Task<bool> HasPolicyAsync(string pin)
    {
        Clock.Log("ФОМС: проверяю полис...");
        await Task.Delay(1000);   // запрос в ФОМС идёт 1 секунду
        Clock.Log("ФОМС: ответ получен");
        return !_withoutPolicy.Contains(pin);
    }
}