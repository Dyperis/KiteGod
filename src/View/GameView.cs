using System;
using Godot;
using KiteGod.Core;

namespace KiteGod.View;

/// <summary>
/// The main scene: runs the game at a fixed tick, turns keys and clicks into
/// calls on Game, and keeps the map scaled to the window. It holds no rules.
/// </summary>
public partial class GameView : Control
{
    private const double TickSeconds = 0.016;
    // After a long stall, drop the lost time instead of fast-forwarding.
    private const double MaxCatchUpSeconds = 0.25;

    private readonly Game _game = new();
    private double _pendingSeconds;
    private Vector2 _cursor;
    private WorldView _world = null!;
    private ScreenView _screen = null!;
    private Control _bottomBar = null!;
    private Button _wasdButton = null!;
    private Button _mouseButton = null!;

    public override void _Ready()
    {
        _world = GetNode<WorldView>("World");
        _screen = GetNode<ScreenView>("Screen");
        _bottomBar = GetNode<Control>("BottomBar");
        _wasdButton = GetNode<Button>("BottomBar/Row/WasdButton");
        _mouseButton = GetNode<Button>("BottomBar/Row/MouseButton");
        _world.Game = _game;
        _screen.Game = _game;
        _wasdButton.Pressed += () => SetMode(ControlMode.Wasd);
        _mouseButton.Pressed += () => SetMode(ControlMode.Mouse);
        SetMode(ControlMode.Wasd);

        Window window = GetWindow();
        window.MinSize = new Vector2I(640, 400);
        window.SizeChanged += MatchScreenScale;
        MatchScreenScale();
    }

    // Keeps text the same apparent size on Retina and normal screens.
    private void MatchScreenScale()
    {
        Window window = GetWindow();
        window.ContentScaleFactor = DisplayServer.ScreenGetScale(window.CurrentScreen);
    }

    private void SetMode(ControlMode mode)
    {
        _game.SetMode(mode);
        _wasdButton.SetPressedNoSignal(mode == ControlMode.Wasd);
        _mouseButton.SetPressedNoSignal(mode == ControlMode.Mouse);
    }

    public override void _Process(double delta)
    {
        _pendingSeconds = Math.Min(_pendingSeconds + delta, MaxCatchUpSeconds);
        while (_pendingSeconds >= TickSeconds)
        {
            _pendingSeconds -= TickSeconds;
            _game.Update(TickSeconds, Axis(Key.A, Key.D), Axis(Key.W, Key.S));
        }

        Vector2 playArea = new(Size.X, Size.Y - _bottomBar.Size.Y);
        _world.Visible = _game.State != GameState.Title;
        _world.FitInto(playArea);
        _world.Refresh();
        _screen.PlayAreaHeight = playArea.Y;
        _screen.QueueRedraw();
    }

    private static int Axis(Key negative, Key positive)
    {
        return (Input.IsKeyPressed(positive) ? 1 : 0) - (Input.IsKeyPressed(negative) ? 1 : 0);
    }

    // Follows the cursor everywhere, also over the controls bar.
    public override void _Input(InputEvent input)
    {
        if (input is InputEventMouse mouse)
        {
            _cursor = mouse.Position;
        }
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is InputEventKey { Pressed: true } key)
        {
            OnKeyPressed(key);
        }
        else if (input is InputEventMouseButton { Pressed: true } click
            && click.ButtonIndex is MouseButton.Left or MouseButton.Right or MouseButton.Middle)
        {
            OnClick(click.Position);
        }
    }

    private void OnKeyPressed(InputEventKey key)
    {
        // Holding the attack key keeps trying to shoot; other keys act once.
        Key attackKey = _game.Mode == ControlMode.Mouse ? Key.A : Key.Space;
        if (key.Keycode == attackKey && !_screen.HowToPlayOpen)
        {
            Vector2 cursor = CursorOnMap();
            _game.TryAttack(cursor.X, cursor.Y);
            return;
        }
        if (key.Echo)
        {
            return;
        }
        if (_screen.HowToPlayOpen)
        {
            if (key.Keycode is Key.Escape or Key.H)
            {
                _screen.HowToPlayOpen = false;
            }
            return;
        }
        switch (key.Keycode)
        {
            case Key.Escape:
                if (_game.State is GameState.Playing or GameState.Paused)
                {
                    _game.TogglePause();
                }
                else
                {
                    GetTree().Quit();
                }
                break;
            case Key.F:
                ToggleMaximized();
                break;
            case Key.H:
                _screen.HowToPlayOpen = _game.State == GameState.Title;
                break;
            case Key.Enter or Key.KpEnter:
                _game.StartGame();
                break;
            case Key.R:
                _game.Retry();
                break;
            case Key.N:
                _game.SkipLevel();
                break;
            case Key.L:
                _game.RestartLevel();
                break;
            case Key.G:
                _game.RestartGame();
                break;
            case Key.Q:
                if (_game.State == GameState.Paused)
                {
                    GetTree().Quit();
                }
                break;
            case Key.Key1:
                UseBoost(0);
                break;
            case Key.Key2:
                UseBoost(1);
                break;
            case Key.Key3:
                UseBoost(2);
                break;
        }
    }

    private void OnClick(Vector2 position)
    {
        if (_game.State == GameState.Title)
        {
            if (!_screen.HowToPlayOpen && _screen.HowToPlayButton.HasPoint(position))
            {
                _screen.HowToPlayOpen = true;
            }
        }
        else if (_game.State == GameState.Paused)
        {
            ChoosePauseOption(_screen.PauseOptionAt(position));
        }
        else if (_game.Mode == ControlMode.Mouse)
        {
            Vector2 target = _world.ToMap(position);
            _game.SetMoveTarget(target.X, target.Y);
        }
    }

    private void ChoosePauseOption(int option)
    {
        switch (option)
        {
            case 0:
                _game.TogglePause();
                break;
            case 1:
                _game.RestartLevel();
                break;
            case 2:
                _game.RestartGame();
                break;
            case 3:
                GetTree().Quit();
                break;
        }
    }

    private void UseBoost(int slot)
    {
        Vector2 cursor = CursorOnMap();
        _game.UseBoost(slot, cursor.X, cursor.Y);
    }

    private Vector2 CursorOnMap() => _world.ToMap(_cursor);

    private void ToggleMaximized()
    {
        Window window = GetWindow();
        window.Mode = window.Mode == Window.ModeEnum.Maximized
            ? Window.ModeEnum.Windowed : Window.ModeEnum.Maximized;
    }
}
