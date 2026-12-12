using Microsoft.Maui.Graphics;

namespace StudyDeck.Controls;

public class RoundedProgressBar : GraphicsView, IDrawable
{
    public static readonly BindableProperty ProgressProperty =
        BindableProperty.Create(
            nameof(Progress),
            typeof(double),
            typeof(RoundedProgressBar),
            0.0,
            propertyChanged: OnAppearanceChanged);

    public static readonly BindableProperty FillColorProperty =
        BindableProperty.Create(
            nameof(FillColor),
            typeof(Color),
            typeof(RoundedProgressBar),
            Colors.RoyalBlue,
            propertyChanged: OnAppearanceChanged);

    public static readonly BindableProperty TrackColorProperty =
        BindableProperty.Create(
            nameof(TrackColor),
            typeof(Color),
            typeof(RoundedProgressBar),
            Colors.LightGray,
            propertyChanged: OnAppearanceChanged);

    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public Color FillColor
    {
        get => (Color)GetValue(FillColorProperty);
        set => SetValue(FillColorProperty, value);
    }

    public Color TrackColor
    {
        get => (Color)GetValue(TrackColorProperty);
        set => SetValue(TrackColorProperty, value);
    }

    public RoundedProgressBar()
    {
        Drawable = this;

        HeightRequest = 18;
        VerticalOptions = LayoutOptions.Center;
        InputTransparent = true;
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        float width = dirtyRect.Width;
        float height = dirtyRect.Height;

        if (width <= 0 || height <= 0)
            return;

        float radius = Math.Min(width, height) / 2;

        canvas.FillColor = TrackColor;

        canvas.FillRoundedRectangle(
            dirtyRect.X,
            dirtyRect.Y,
            width,
            height,
            radius);

        if (!double.IsFinite(Progress))
            return;

        float fillWidth =
            width * (float)Math.Clamp(Progress, 0, 1);

        if (fillWidth <= 0)
            return;

        float fillRadius = Math.Min(fillWidth, height) / 2;

        canvas.FillColor = FillColor;

        canvas.FillRoundedRectangle(
            dirtyRect.X,
            dirtyRect.Y,
            fillWidth,
            height,
            fillRadius);
    }

    private static void OnAppearanceChanged(
        BindableObject bindable,
        object oldValue,
        object newValue)
    {
        ((RoundedProgressBar)bindable).Invalidate();
    }
}