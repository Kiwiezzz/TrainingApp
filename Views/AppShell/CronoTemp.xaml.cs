using Plugin.Maui.Audio;
using System;
using System.Timers;

namespace TrainingApp.Views.AppShell;

public partial class CronoTemp : ContentPage
{
    private TimeSpan tiempoInicial;
    private int initialDseconds => (int)tiempoInicial.TotalMilliseconds / 100;
    private int tiempoTranscurrido;
    private int _remainingDSeconds => Math.Max(0, initialDseconds - tiempoTranscurrido);
    static string StringDSeconds(int dSeconds) => TimeSpan.FromMilliseconds(Math.Max(0, dSeconds) * 100).ToString(@"mm\:ss\.f");

    private bool ejecutando;
    private bool temporizador;

    private readonly System.Timers.Timer mainTimer = new System.Timers.Timer(100);
    private IAudioPlayer? _audioPlayer;

    public CronoTemp()
    {
        InitializeComponent();
        mainTimer.Elapsed += TimerAlTranscurrir;
        _ = IniciarReproductorAsync();

        if (initialDseconds > 0)
        {
            temporizador = true;
            lblTiempo.Text = StringDSeconds(initialDseconds);
        }
    }

    protected override void OnDisappearing()
    {
        mainTimer.Stop();
        ejecutando = false;
        _audioPlayer?.Stop();
        base.OnDisappearing();
    }

    private void Actualizar(object? sender, EventArgs e)
    {
        int mins = int.TryParse(entMinutos.Text?.Trim(), out int m) ? Math.Clamp(m, 0, 59) : 0;
        int secs = int.TryParse(entSegundos.Text?.Trim(), out int s) ? Math.Clamp(s, 0, 59) : 0;

        tiempoInicial = new TimeSpan(0, 0, mins, secs);
        temporizador = initialDseconds > 0;
        Reiniciar();
    }

    private void TimerAlTranscurrir(object? sender, ElapsedEventArgs e)
    {
        tiempoTranscurrido++;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (temporizador)
            {
                lblTiempo.Text = StringDSeconds(_remainingDSeconds);
                if (_remainingDSeconds <= 0)
                {
                    mainTimer.Stop();
                    ejecutando = false;
                    btnInicioPausa.Source = "play";
                    ActivateAlarm();
                }
            }
            else
            {
                lblTiempo.Text = StringDSeconds(tiempoTranscurrido);
            }
        });
    }

    private void BtnInicioPausa_Clicked(object? sender, EventArgs e)
    {
        if (ejecutando)
        {
            mainTimer.Stop();
            ejecutando = false;
            btnInicioPausa.Source = "play";
        }
        else
        {
            mainTimer.Start();
            ejecutando = true;
            btnInicioPausa.Source = "pause";
        }
    }

    private void BtnReiniciar_Clicked(object? sender, EventArgs e)
    {
        Reiniciar();
    }

    private void Reiniciar()
    {
        ejecutando = false;
        mainTimer.Stop();
        tiempoTranscurrido = 0;

        lblTiempo.Text = temporizador ? StringDSeconds(initialDseconds) : StringDSeconds(0);
        btnInicioPausa.Source = "play";
    }

    private async Task IniciarReproductorAsync()
    {
        try
        {
            var stream = await FileSystem.OpenAppPackageFileAsync("alarm.mp3");
            _audioPlayer = AudioManager.Current.CreatePlayer(stream);
        }
        catch
        {
            _audioPlayer = null;
        }
    }

    private void ActivateAlarm()
    {
        btnParar.IsVisible = true;
        _audioPlayer?.Play();
    }

    private void OnStopAlarmClicked(object? sender, EventArgs e)
    {
        btnParar.IsVisible = false;
        _audioPlayer?.Stop();
    }

    private void OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is not Entry entry) return;

        if (string.IsNullOrEmpty(e.NewTextValue))
            return;

        if (!int.TryParse(e.NewTextValue, out int value) || value < 0 || value > 59)
        {
            entry.Text = e.OldTextValue ?? string.Empty;
        }
    }
}
