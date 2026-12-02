using Godot;
using System.Collections.Generic;
using ProjectXBossArenaPrototype;

public partial class PlayerInventory : Node
{
	public static PlayerInventory Instance { get; private set; }

	public class InventoryItem
	{
		public string Id { get; set; }
		public string Name { get; set; }
		public string Description { get; set; }
		public Texture2D Icon { get; set; }
		public int Quantity { get; set; }
	}

	private const int TotalSlots = 15;
	private const int Columns = 5;

	private readonly List<InventoryItem> _items = new();
	private CanvasLayer _uiLayer;
	private Label _selectedTitleLabel;
	private Label _selectedDescLabel;
	private bool _isOpen = false;

	// Initializes the singleton instance and keeps input active while paused
	public override void _Ready()
	{
		Instance = this;
		ProcessMode = ProcessModeEnum.Always;
	}

	// Listens for the Q key (toggle_inventory) or Escape to open/close the inventory
	public override void _UnhandledInput(InputEvent input)
	{
		if (input.IsActionPressed("toggle_inventory"))
		{
			ToggleInventory();
			GetViewport().SetInputAsHandled();
		}
		else if (_isOpen && input is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Escape)
		{
			CloseInventory();
			GetViewport().SetInputAsHandled();
		}
	}

	// Adds a new item or stacks onto an existing one and refreshes the UI if open
	public void AddItem(string id, string name, string description, string iconPath = "", int amount = 1)
	{
		var existing = _items.Find(i => i.Id == id);
		if (existing != null)
		{
			existing.Quantity += amount;
		}
		else
		{
			Texture2D icon = null;
			if (!string.IsNullOrEmpty(iconPath) && ResourceLoader.Exists(iconPath))
			{
				icon = GD.Load<Texture2D>(iconPath);
			}

			_items.Add(new InventoryItem
			{
				Id = id,
				Name = name,
				Description = description,
				Icon = icon,
				Quantity = amount
			});
		}

		if (_isOpen)
		{
			RefreshUI();
		}
	}

	// Checks whether the player currently holds at least one of the given item ID
	public bool HasItem(string id) => _items.Exists(i => i.Id == id && i.Quantity > 0);

	// Switches the inventory window between open and closed states
	public void ToggleInventory()
	{
		if (_isOpen) CloseInventory();
		else OpenInventory();
	}

	// Opens the inventory UI and freezes player movement
	public void OpenInventory()
	{
		if (_isOpen) return;
		_isOpen = true;
		SetPlayerLocked(true);
		RefreshUI();
	}

	// Closes and destroys the inventory UI and unlocks player movement
	public void CloseInventory()
	{
		if (!_isOpen) return;
		_isOpen = false;

		if (IsInstanceValid(_uiLayer))
		{
			_uiLayer.QueueFree();
			_uiLayer = null;
		}

		SetPlayerLocked(false);
	}

	// Builds the retro window, 5x3 slot grid, item info panel, and close button
	private void RefreshUI()
	{
		if (IsInstanceValid(_uiLayer))
		{
			_uiLayer.QueueFree();
		}

		_uiLayer = new CanvasLayer { Layer = 40 };
		var root = new Control
		{
			Name = "InventoryUI",
			Size = new Vector2(1920, 1080),
			MouseFilter = Control.MouseFilterEnum.Stop,
			Theme = PXRetroUI.MakeTheme()
		};
		_uiLayer.AddChild(root);

		root.AddChild(new ColorRect
		{
			Size = root.Size,
			Color = new Color(0.02f, 0.04f, 0.07f, 0.78f),
			MouseFilter = Control.MouseFilterEnum.Ignore
		});

		var panel = PXRetroUI.Panel(root, new Rect2(600, 180, 720, 720));
		PXRetroUI.Label(panel, "INVENTORY", new Rect2(40, 28, 640, 52), 40, new Color("55ead4"));

		var grid = new GridContainer
		{
			Columns = Columns,
			Position = new Vector2(96, 104)
		};
		grid.AddThemeConstantOverride("h_separation", 16);
		grid.AddThemeConstantOverride("v_separation", 16);
		panel.AddChild(grid);

		for (int i = 0; i < TotalSlots; i++)
		{
			InventoryItem item = i < _items.Count ? _items[i] : null;
			grid.AddChild(CreateSlotBox(item));
		}

		var infoBox = new Panel
		{
			Position = new Vector2(40, 440),
			Size = new Vector2(640, 150)
		};
		var infoStyle = new StyleBoxFlat
		{
			BgColor = new Color(0.03f, 0.07f, 0.11f, 0.95f),
			BorderColor = new Color(0.22f, 0.55f, 0.58f, 0.8f)
		};
		infoStyle.SetBorderWidthAll(2);
		infoBox.AddThemeStyleboxOverride("panel", infoStyle);
		panel.AddChild(infoBox);

		_selectedTitleLabel = PXRetroUI.Label(infoBox, "HOVER OR CLICK A SLOT", new Rect2(20, 16, 600, 38), 26, new Color("ffd166"));
		_selectedDescLabel = PXRetroUI.Label(infoBox, "SELECT AN ITEM TO VIEW ITS DATA.", new Rect2(20, 58, 600, 78), 20, new Color("cde7e3"));
		_selectedDescLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;

		if (_items.Count > 0)
		{
			ShowItemDetails(_items[0]);
		}

		PXRetroUI.Button(panel, "CLOSE  [ Q / ESC ]", new Rect2(40, 616, 640, 64), CloseInventory);

		GetTree().Root.AddChild(_uiLayer);
	}

	// Creates a single square inventory slot with hover highlighting, scaled icon, and stack count
	private Control CreateSlotBox(InventoryItem item)
	{
		var slot = new Panel
		{
			CustomMinimumSize = new Vector2(92, 92),
			ClipContents = true,
			MouseFilter = Control.MouseFilterEnum.Stop
		};

		var normalStyle = new StyleBoxFlat
		{
			BgColor = new Color(0.04f, 0.09f, 0.14f, 0.95f),
			BorderColor = item != null ? new Color("55ead4") : new Color(0.2f, 0.35f, 0.4f, 0.7f)
		};
		normalStyle.SetBorderWidthAll(3);

		var hoverStyle = new StyleBoxFlat
		{
			BgColor = new Color(0.08f, 0.18f, 0.24f, 0.98f),
			BorderColor = new Color("ffd166")
		};
		hoverStyle.SetBorderWidthAll(3);

		slot.AddThemeStyleboxOverride("panel", normalStyle);

		slot.MouseEntered += () =>
		{
			slot.AddThemeStyleboxOverride("panel", hoverStyle);
			if (item != null) ShowItemDetails(item);
		};

		slot.MouseExited += () =>
		{
			slot.AddThemeStyleboxOverride("panel", normalStyle);
		};

		if (item != null)
		{
			if (item.Icon != null)
			{
				// Auto-scales any PNG texture to fit cleanly inside a 64x64 area centered in the 92x92 box
				Vector2 texSize = item.Icon.GetSize();
				float maxDimension = Mathf.Max(texSize.X, texSize.Y);
				float fitScale = maxDimension > 0 ? 64f / maxDimension : 1f;

				var sprite = new Sprite2D
				{
					Texture = item.Icon,
					Position = new Vector2(46, 46), // Exact center of the 92x92 slot
					Scale = new Vector2(fitScale, fitScale),
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest
				};
				slot.AddChild(sprite);
			}
			else
			{
				var fallback = PXRetroUI.Label(slot, item.Name.Length >= 3 ? item.Name[..3].ToUpper() : item.Name.ToUpper(),
					new Rect2(8, 28, 76, 36), 22, new Color("ffd166"));
				fallback.HorizontalAlignment = HorizontalAlignment.Center;
				fallback.MouseFilter = Control.MouseFilterEnum.Ignore;
			}

			if (item.Quantity > 1)
			{
				var qtyLabel = PXRetroUI.Label(slot, item.Quantity.ToString(), new Rect2(44, 58, 40, 28), 20, Colors.White);
				qtyLabel.HorizontalAlignment = HorizontalAlignment.Right;
				qtyLabel.MouseFilter = Control.MouseFilterEnum.Ignore;
			}
		}

		return slot;
	}

	// Updates the bottom info box with the selected item's name and description
	private void ShowItemDetails(InventoryItem item)
	{
		if (_selectedTitleLabel != null)
			_selectedTitleLabel.Text = item.Quantity > 1 ? $"{item.Name} (x{item.Quantity})" : item.Name;

		if (_selectedDescLabel != null)
			_selectedDescLabel.Text = item.Description;
	}

	// Locks or unlocks player movement while the inventory is open
	private void SetPlayerLocked(bool locked)
	{
		foreach (Node node in GetTree().GetNodesInGroup("Player"))
		{
			if (node is PXArenaPlayer combatPlayer) combatPlayer.Locked = locked;
			else node.Set("locked", locked);

			if (node is CharacterBody2D body) body.Velocity = Vector2.Zero;
		}
	}
}
