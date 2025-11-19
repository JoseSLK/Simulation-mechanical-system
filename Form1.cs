using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Globalization;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Octave.NET;

namespace Sistema_mecanico
{
    public partial class Form1: Form
    {
        int j = 0;
        double[] vectorX1;
        double[] vectorX2;
        double[] vectorT;

        double factor;
        //Posicion en x de las masas
        int Masa1xInicial;
        int Masa2xInicial;
        
        //Posiciones de los muros (fijos)
        int MuroIzquierdoX;
        int MuroDerechoX;


        public Form1()
        {
            InitializeComponent();
        }

        private void label6_Click(object sender, EventArgs e)
        {

        }

        private void ProcesarButton_Click(object sender, EventArgs e)
        {
            ResetearSimulacion();

            //Obtener datos de los inputs
            var culture = CultureInfo.InvariantCulture;

            double m1 = double.Parse(Masa1TextBox.Text, culture);
            double m2 = double.Parse(Masa2TextBox.Text, culture);

            double k1 = double.Parse(Resorte1TextBox.Text, culture);
            double k2 = double.Parse(Resorte2TextBox.Text, culture);

            double b1 = double.Parse(Amortiguador1TextBox.Text, culture);
            double b2 = double.Parse(Amortiguador2TextBox.Text, culture);
            double b3 = double.Parse(Amortiguador3TextBox.Text, culture);

            factor = double.Parse(FactorTextBox.Text, culture);
            double elementos = double.Parse(ElementosTextBox.Text, culture);

            //Incializar posiciones
            Masa1xInicial = Masa1PictureBox.Location.X;
            Masa2xInicial = Masa2PictureBox.Location.X;

            // Los muros son fijos, guardamos sus posiciones de referencia
            MuroIzquierdoX = MuroIzquieroPictureBox.Location.X + MuroIzquieroPictureBox.Width; // Borde derecho
            MuroDerechoX = MuroDerechoPictureBox.Location.X; // Borde izquierdo

            //Ajustes visuales
            Resorte1PictureBox.SizeMode = PictureBoxSizeMode.StretchImage;
            Resorte2PictureBox.SizeMode = PictureBoxSizeMode.StretchImage;
            Amortiguador1PictureBox.SizeMode = PictureBoxSizeMode.StretchImage;
            Amortiguador2PictureBox.SizeMode = PictureBoxSizeMode.StretchImage;
            Amortiguador3PictureBox.SizeMode = PictureBoxSizeMode.StretchImage;

            var Octave = new OctaveContext();

            // Fórmulas corregidas para fuerza aplicada en Masa 1:
            // Denominador comun (Delta)
            // G1 = X1/F = (m2*s^2 + (b2+b3)*s + k2) / Delta
            // G2 = X2/F = (b2*s) / Delta

            string instrucciones =
                                      "clc;"
                                    + "clear;"
                                    + "pkg load control;"
                                    + "s = tf('s');"
                                    + "m1=" + m1.ToString(culture) + ";"
                                    + "m2=" + m2.ToString(culture) + ";"
                                    + "b1=" + b1.ToString(culture) + ";"
                                    + "b2=" + b2.ToString(culture) + ";"
                                    + "b3=" + b3.ToString(culture) + ";"
                                    + "k1=" + k1.ToString(culture) + ";"
                                    + "k2=" + k2.ToString(culture) + ";"
                                    
                                    + "Delta = ((m2*s^2 + (b2+b3)*s + k2)*(m1*s^2 + (b1+b2)*s + k1) - (b2*s)^2);"

                                    // G1 (Posición Masa 1 ante fuerza en Masa 1)
                                    + "G1 = (m2*s^2 + (b2+b3)*s + k2) / Delta;"

                                    // G2 (Posición Masa 2 ante fuerza en Masa 1)
                                    + "G2 = (b2*s) / Delta;"

                                    // Calculamos Step e Impulse
                                    + "[y1_step, t] = step(G1);"
                                    + "c = length(y1_step);"
                                    + "tiempo = t(c);" // Tiempo total basado en la estabilización del step
                                    
                                    // Simulamos con resolución definida por 'elementos'
                                    + "t_sim = linspace(0, tiempo, " + elementos.ToString(culture) + ");"
                                    
                                    // Respuesta al Paso (para gráficas)
                                    + "[y1_step, ~] = step(G1, t_sim);"
                                    + "[y2_step, ~] = step(G2, t_sim);"
                                    
                                    // Respuesta al Impulso (para animación "retorno a equilibrio")
                                    + "[y1_imp, ~] = impulse(G1, t_sim);"
                                    + "[y2_imp, ~] = impulse(G2, t_sim);";

            Octave.Execute(instrucciones);

            // Extraemos los vectores.
            // USAMOS EL IMPULSO PARA LA ANIMACIÓN para que vuelva al equilibrio (0)
            vectorX1 = Octave.Execute("y1_imp").AsVector();
            vectorX2 = Octave.Execute("y2_imp").AsVector();
            vectorT = Octave.Execute("t_sim").AsVector();
            
            // Datos auxiliares para gráficas
            var stepX1 = Octave.Execute("y1_step").AsVector();
            var stepX2 = Octave.Execute("y2_step").AsVector();

            // ================================
            //   VISUALIZACIÓN DE RESULTADOS
            // ================================

            double tiempoTotal = vectorT[vectorT.Length - 1];
            LabelTiempoTotal.Text = "Tiempo total de simulación: " + tiempoTotal.ToString("0.000") + " s";

            // Métricas principales (basadas en la respuesta al impulso que usamos para animar)
            double maxImpulsoM1 = vectorX1.Max();
            int idxMaxM1 = Array.IndexOf(vectorX1, maxImpulsoM1);
            double tiempoMaxM1 = vectorT[idxMaxM1];

            double maxImpulsoM2 = vectorX2.Max();
            int idxMaxM2 = Array.IndexOf(vectorX2, maxImpulsoM2);
            double tiempoMaxM2 = vectorT[idxMaxM2];

            double mayorValorSalida = maxImpulsoM1;
            double tiempoMayorValor = tiempoMaxM1;
            string elementoMayorValor = "Masa 1";

            if (maxImpulsoM2 > mayorValorSalida)
            {
                mayorValorSalida = maxImpulsoM2;
                tiempoMayorValor = tiempoMaxM2;
                elementoMayorValor = "Masa 2";
            }

            LabelMayorSalidaValor.Text = $"Mayor valor de salida: {mayorValorSalida:0.000} ({elementoMayorValor})";
            LabelMayorSalidaTiempo.Text = $"Tiempo mayor valor: {tiempoMayorValor:0.000} s";

            // Mostrar Fórmulas simbólicas (aproximadas para visualización)
            LabelG1.Text = "G1(s) = (m2*s^2 + (b2+b3)*s + k2) / Δ(s)";
            LabelG2.Text = "G2(s) = (b2*s) / Δ(s)";

            // ================================
            //      GRÁFICOS RESPUESTA AL PASO
            // ================================
            ChartPasoM1.Series[0].Points.Clear();
            ChartPasoM2.Series[0].Points.Clear();
            for (int i = 0; i < vectorT.Length; i++)
            {
                ChartPasoM1.Series[0].Points.AddXY(vectorT[i], stepX1[i]);
                ChartPasoM2.Series[0].Points.AddXY(vectorT[i], stepX2[i]);
            }
            
            LabelMaxPasoM1.Text = "Máx Paso M1: " + stepX1.Max().ToString("0.000");
            LabelMinPasoM1.Text = "Mín Paso M1: " + stepX1.Min().ToString("0.000");
            LabelMaxPasoM2.Text = "Máx Paso M2: " + stepX2.Max().ToString("0.000");
            LabelMinPasoM2.Text = "Mín Paso M2: " + stepX2.Min().ToString("0.000");

            // Ajuste automático del factor si es necesario (basado en el impulso que es lo que animamos)
            double rangoMovimiento = Math.Max(
                vectorX1.Max() - vectorX1.Min(),
                vectorX2.Max() - vectorX2.Min()
            );
            
            // Espacio libre aprox
            int espacioDisponible = MuroDerechoX - MuroIzquierdoX - Masa1PictureBox.Width - Masa2PictureBox.Width;
            if (rangoMovimiento > 0.0001 && factor < 10) // Si el usuario puso factor bajo, ayudamos
            {
                factor = (int)((espacioDisponible * 0.3) / rangoMovimiento);
            }

            // ================================
            //    RESPUESTA AL IMPULSO (Gráficas)
            // ================================
            ChartImpulsoM1.Series[0].Points.Clear();
            ChartImpulsoM2.Series[0].Points.Clear();

            for (int i = 0; i < vectorT.Length; i++)
            {
                ChartImpulsoM1.Series[0].Points.AddXY(vectorT[i], vectorX1[i]);
                ChartImpulsoM2.Series[0].Points.AddXY(vectorT[i], vectorX2[i]);
            }

            LabelMaxImpulsoM1.Text = "Máx Imp M1: " + vectorX1.Max().ToString("0.000");
            LabelMinImpulsoM1.Text = "Mín Imp M1: " + vectorX1.Min().ToString("0.000");
            LabelMaxImpulsoM2.Text = "Máx Imp M2: " + vectorX2.Max().ToString("0.000");
            LabelMinImpulsoM2.Text = "Mín Imp M2: " + vectorX2.Min().ToString("0.000");

            j = 0;
            timer1.Enabled = true;
        }

        private void ResetearSimulacion()
        {
            timer1.Enabled = false;
            j = 0;
            vectorX1 = Array.Empty<double>();
            vectorX2 = Array.Empty<double>();
            vectorT = Array.Empty<double>();

            ChartPasoM1.Series[0].Points.Clear();
            ChartPasoM2.Series[0].Points.Clear();
            ChartImpulsoM1.Series[0].Points.Clear();
            ChartImpulsoM2.Series[0].Points.Clear();

            LabelTiempoTotal.Text = "Tiempo total de simulación: -";
            LabelMayorSalidaValor.Text = "Mayor valor de salida: -";
            LabelMayorSalidaTiempo.Text = "Tiempo mayor valor: -";
            LabelMaxPasoM1.Text = "Máx Paso M1: -";
            LabelMinPasoM1.Text = "Mín Paso M1: -";
            LabelMaxPasoM2.Text = "Máx Paso M2: -";
            LabelMinPasoM2.Text = "Mín Paso M2: -";
            LabelMaxImpulsoM1.Text = "Máx Imp M1: -";
            LabelMinImpulsoM1.Text = "Mín Imp M1: -";
            LabelMaxImpulsoM2.Text = "Máx Imp M2: -";
            LabelMinImpulsoM2.Text = "Mín Imp M2: -";
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            OctaveContext.OctaveSettings.OctaveCliPath = @"C:\Users\josel\Desktop\octave-10.3.0-w64\octave-10.3.0-w64\mingw64\bin\octave-cli.exe";
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            // 1. Calcular nuevas posiciones ideales basadas en el desplazamiento
            // Como usamos Impulso, vectorX tiende a 0, así que el sistema vuelve al equilibrio natural.
            int desplazamiento1 = (int)(vectorX1[j] * factor);
            int desplazamiento2 = (int)(vectorX2[j] * factor);

            int nuevaPosM1 = Masa1xInicial + desplazamiento1;
            int nuevaPosM2 = Masa2xInicial + desplazamiento2;

            // 2. Definir límites físicos
            int limiteIzquierdo = MuroIzquierdoX;
            int limiteDerecho = MuroDerechoX;
            int margen = 0; // Permitir contacto pero no solapamiento

            // 3. Validar colisiones con Muros
            // Masa 1 vs Muro Izquierdo
            if (nuevaPosM1 < limiteIzquierdo) 
                nuevaPosM1 = limiteIzquierdo;
            
            // Masa 2 vs Muro Derecho
            if (nuevaPosM2 + Masa2PictureBox.Width > limiteDerecho) 
                nuevaPosM2 = limiteDerecho - Masa2PictureBox.Width;

            // 4. Validar colisión entre Masas (Masa 1 no puede pasar a la derecha de Masa 2)
            // El borde derecho de M1 no debe superar el borde izquierdo de M2
            if (nuevaPosM1 + Masa1PictureBox.Width + margen > nuevaPosM2)
            {
                // Conflicto: Las masas se tocan. 
                // Opción simple: Repartir el solapamiento o bloquear. 
                // Bloqueamos M1 para que no empuje a M2 fuera de su límite, y viceversa.
                
                // Ajustar M2 para que esté justo a la derecha de M1 (respetando muro derecho)
                nuevaPosM2 = nuevaPosM1 + Masa1PictureBox.Width + margen;
                
                // Si esto empuja a M2 contra el muro derecho, corregimos M2 y luego M1
                if (nuevaPosM2 + Masa2PictureBox.Width > limiteDerecho)
                {
                    nuevaPosM2 = limiteDerecho - Masa2PictureBox.Width;
                    // Reajustamos M1 hacia atrás
                    nuevaPosM1 = nuevaPosM2 - Masa1PictureBox.Width - margen;
                }
            }
            
            // Re-validación final muro izquierdo (por si el reajuste empujó M1 muy atrás)
             if (nuevaPosM1 < limiteIzquierdo) 
                nuevaPosM1 = limiteIzquierdo;


            // 5. Aplicar posiciones a los controles visuales
            Masa1PictureBox.Location = new Point(nuevaPosM1, Masa1PictureBox.Location.Y);
            Masa2PictureBox.Location = new Point(nuevaPosM2, Masa2PictureBox.Location.Y);


            // 6. Actualizar Resortes y Amortiguadores según la nueva geometría
            // Conexión: MuroIzq -> Masa1
            ActualizarConector(Resorte1PictureBox, MuroIzquierdoX, nuevaPosM1);
            ActualizarConector(Amortiguador1PictureBox, MuroIzquierdoX, nuevaPosM1);

            // Conexión: Masa1 -> Masa2
            int finMasa1 = nuevaPosM1 + Masa1PictureBox.Width;
            ActualizarConector(Amortiguador2PictureBox, finMasa1, nuevaPosM2);

            // Conexión: Masa2 -> MuroDer
            int finMasa2 = nuevaPosM2 + Masa2PictureBox.Width;
            ActualizarConector(Resorte2PictureBox, finMasa2, MuroDerechoX);
            ActualizarConector(Amortiguador3PictureBox, finMasa2, MuroDerechoX);

            // Avanzar animación
            j++;
            if (j >= vectorX1.Length)
            {
                timer1.Enabled = false;
            }
        }

        // Método auxiliar para manejar el dibujo de resortes/amortiguadores
        private void ActualizarConector(PictureBox pb, int xInicio, int xFin)
        {
            int ancho = xFin - xInicio;
            
            // Evitar anchos negativos o invisibles
            if (ancho < 5) ancho = 5; 
            
            pb.Location = new Point(xInicio, pb.Location.Y);
            pb.Width = ancho;
        }

        private void tabPage1_Click(object sender, EventArgs e) { }
        private void label4_Click(object sender, EventArgs e) { }
        private void FactorTextBox_TextChanged(object sender, EventArgs e) { }
        private void label5_Click(object sender, EventArgs e) { }
        private void ElementosTextBox_TextChanged(object sender, EventArgs e) { }
        private void LabelMinPasoM1_Click(object sender, EventArgs e) { }
    }
}
