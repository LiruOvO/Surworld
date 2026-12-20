using UnityEngine;

//Скрипт що чіпляється до предметів які можна збирати в інвентар
public class Collectable : MonoBehaviour
{
    public CollectableType type;
    public Sprite icon;
    private Inventory_UI inventoryScript;
    public int maxAllowed = 100;

    public int priceToSell;
    public int priceToBuy;
    public string localizationKey;

    public bool isConsumable;
    [ShowIf("isConsumable", true)] public int foodToRecover;

    [ShowIf("isConsumable", false)] public int damage;
    [ShowIf("isConsumable", false)] public Sprite[] spritesForAnimation;    

    private void Start()
    {
        inventoryScript = FindFirstObjectByType<Inventory_UI>();
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        Player player = collision.GetComponent<Player>(); //Якщо це гравець то матиме компонент плеєр, якщо ж ні, то значення була нал
        if (player != null)
        {
            //Предмет зникає тільки якщо може підібратись в інвентар
            bool addedSuccessfully = player.inventory.Add(this);
            if (addedSuccessfully)
            {
                inventoryScript.Refresh();
                Destroy(this.gameObject);
            }
        }
    }
}

public enum CollectableType
{
    NONE, WOODEN_PICKAXE, STONE_PICKAXE, COPPER_PICKAXE,
    STONE, COPPER, STICK, WOOD, LEAF, BLUEBERRY,
    IRON_PICKAXE, WOODEN_AXE, STONE_AXE, COPPER_AXE, IRON_AXE, IRON, COAL,
    SLIME, STRAWBERRY, APPLE, EGG, CHICKEN_FEATHER, CHICKEN_MEAT
}




