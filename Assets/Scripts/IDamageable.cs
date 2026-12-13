// Усе, що може отримувати шкоду: гравець, зомбі, бочки, ящики.
// Вибухи, пастки й (далі) атаки викликають TakeDamage, не знаючи, хто саме перед ними.
public interface IDamageable
{
    void TakeDamage(float amount);
}
