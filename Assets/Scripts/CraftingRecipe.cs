using System;
using UnityEngine;

[Serializable]
public class RecipeIngredient
{
    public ItemData item;
    public int amount = 1;
}

// Рецепт крафту. Це файл у Assets, як і ItemData.
// Створюється через: ПКМ → Create → MiniRust → Recipe
[CreateAssetMenu(fileName = "NewRecipe", menuName = "MiniRust/Recipe")]
public class CraftingRecipe : ScriptableObject
{
    public ItemData result;
    public int resultAmount = 1;
    public RecipeIngredient[] ingredients;

    // Чи вистачає в інвентарі всіх інгредієнтів
    public bool CanCraft(Inventory inventory)
    {
        if (result == null || ingredients == null) return false;

        foreach (var ing in ingredients)
            if (ing.item != null && !inventory.Has(ing.item, ing.amount))
                return false;

        return true;
    }

    // Виготовляє предмет: списує інгредієнти й додає результат.
    // Якщо результат не влазить в інвентар, усе повертається назад.
    public bool TryCraft(Inventory inventory)
    {
        if (!CanCraft(inventory)) return false;

        foreach (var ing in ingredients)
            if (ing.item != null)
                inventory.Remove(ing.item, ing.amount);

        int leftover = inventory.Add(result, resultAmount);
        if (leftover > 0)
        {
            // Немає місця: скасовуємо крафт
            inventory.Remove(result, resultAmount - leftover);
            foreach (var ing in ingredients)
                if (ing.item != null)
                    inventory.Add(ing.item, ing.amount);

            Debug.Log("Немає місця в інвентарі!");
            return false;
        }

        AudioManager.Play(Sfx.Craft);
        return true;
    }
}
