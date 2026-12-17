using System.Collections.Immutable;
using SnackQuest.Models;

namespace SnackQuest.Data;

/// <summary>
/// Immutable in-memory catalog of all 9 Snack Quest items (3 per category).
/// </summary>
public static class SnackCatalog
{
    public static readonly ImmutableArray<Snack> Items =
    [
        new Snack(
            Id: "garlic-fries",
            Name: "Crispy Garlic Fries",
            Category: SnackCategory.Savory,
            Tagline: "Golden shoestring fries tossed in roasted garlic and herbs.",
            ImageUrl: "/images/garlic-fries.png"),
        new Snack(
            Id: "cheese-nachos",
            Name: "Loaded Cheese Nachos",
            Category: SnackCategory.Savory,
            Tagline: "Warm tortilla chips layered with melted cheddar and salsa.",
            ImageUrl: "/images/cheese-nachos.png"),
        new Snack(
            Id: "soft-pretzel",
            Name: "Warm Soft Pretzel",
            Category: SnackCategory.Savory,
            Tagline: "Golden baked knot dusted with flaky sea salt.",
            ImageUrl: "/images/soft-pretzel.png"),
        new Snack(
            Id: "choco-cookie",
            Name: "Chocolate Chip Cookie",
            Category: SnackCategory.Sweet,
            Tagline: "Soft-baked brown butter cookie with melty dark chocolate.",
            ImageUrl: "/images/choco-cookie.png"),
        new Snack(
            Id: "strawberry-donut",
            Name: "Strawberry Donut",
            Category: SnackCategory.Sweet,
            Tagline: "Fluffy glazed ring topped with berry icing and sprinkles.",
            ImageUrl: "/images/strawberry-donut.png"),
        new Snack(
            Id: "caramel-churros",
            Name: "Caramel Churros",
            Category: SnackCategory.Sweet,
            Tagline: "Cinnamon-sugar sticks served with warm salted caramel dip.",
            ImageUrl: "/images/caramel-churros.png"),
        new Snack(
            Id: "matcha-latte",
            Name: "Iced Matcha Latte",
            Category: SnackCategory.Drinks,
            Tagline: "Whisked ceremonial matcha swirled over chilled oat milk.",
            ImageUrl: "/images/matcha-latte.png"),
        new Snack(
            Id: "mango-smoothie",
            Name: "Mango Smoothie",
            Category: SnackCategory.Drinks,
            Tagline: "Bright tropical mango blended velvety smooth and frosty.",
            ImageUrl: "/images/mango-smoothie.png"),
        new Snack(
            Id: "bubble-tea",
            Name: "Classic Bubble Tea",
            Category: SnackCategory.Drinks,
            Tagline: "Roasted milk tea poured over chewy brown-sugar tapioca pearls.",
            ImageUrl: "/images/bubble-tea.png")
    ];
}
