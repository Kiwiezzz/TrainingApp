using System;
using System.Threading;

namespace TrainingApp.Services
{
    public static class SafeCancellation
    {
        public static void CancelAndClear(ref CancellationTokenSource? ctsField)
        {
            var previous = Interlocked.Exchange(ref ctsField, null);
            if (previous == null)
                return;

            try
            {
                previous.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // Ya había sido dispuesto; ignorar de forma segura
            }
            catch
            {
                // Nunca permitir que una cancelación tumbe el ciclo de vida de una página
            }
        }

        public static CancellationTokenSource Replace(ref CancellationTokenSource? ctsField)
        {
            var next = new CancellationTokenSource();
            var previous = Interlocked.Exchange(ref ctsField, next);
            if (previous != null)
            {
                try
                {
                    previous.Cancel();
                }
                catch
                {
                }
            }
            return next;
        }
    }
}
