using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Archivo_S_Indexado
{
    public partial class Form1 : Form
    {
        // Archivos físicos ISAM
        private readonly string rutaDatos = "base_datos.dat";
        private readonly string rutaIndice = "base_indice.idx";
        private readonly string rutaConfig = "config.sys";


        // RAM
        private Dictionary<string, long> indiceEnMemoria = new Dictionary<string, long>();

        private string[] cabeceras;

        private char delimitador = ',';
        public Form1()
        {
            InitializeComponent();
        }
        private void Form1_Load(object sender, EventArgs e)
        {
            ConfigurarUI();
            ArrancarMotor();
        }
        private void ConfigurarUI()
        {

            dgvDetalles.Columns.Clear();

            dgvDetalles.Columns.Add("Atributo", "Atributo");
            dgvDetalles.Columns.Add("Valor", "Valor");


            dgvDetalles.Columns[0].ReadOnly = true;

            dgvDetalles.Columns[0].DefaultCellStyle.BackColor =
                System.Drawing.Color.LightGray;


            dgvDetalles.AllowUserToAddRows = false;

            dgvDetalles.AllowUserToDeleteRows = false;

            dgvDetalles.RowHeadersVisible = false;

            dgvDetalles.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;
        }




        //====================================================
        // ARRANCAR MOTOR
        //====================================================

        private void ArrancarMotor()
        {

            indiceEnMemoria.Clear();

            lstIndice.Items.Clear();


            if (!File.Exists(rutaDatos) ||
                !File.Exists(rutaIndice) ||
                !File.Exists(rutaConfig))
                return;



            try
            {

                // cargar config

                string[] config =
                    File.ReadAllLines(rutaConfig, Encoding.UTF8);


                delimitador = config[0][0];

                cabeceras =
                    config[1].Split(delimitador);




                // cargar indice

                foreach (string linea in File.ReadAllLines(rutaIndice))
                {

                    string[] partes =
                        linea.Split(',');


                    if (partes.Length != 2)
                        continue;



                    string id = partes[0];

                    long posicion =
                        long.Parse(partes[1]);


                    indiceEnMemoria[id] = posicion;

                }



                lstIndice.Items.AddRange(
                    indiceEnMemoria.Keys.ToArray());


                ActualizarStatus();

            }
            catch
            {
                MessageBox.Show("Error al cargar base de datos");
            }
        }




        //====================================================
        // IMPORTAR
        //====================================================

        private void btnImportar_Click(object sender, EventArgs e)
        {

            OpenFileDialog ofd = new OpenFileDialog();

            ofd.Filter = "Archivos|*.csv;*.txt";



            if (ofd.ShowDialog() != DialogResult.OK)
                return;


            Cursor = Cursors.WaitCursor;


            try
            {

                string[] lineas =
                    File.ReadAllLines(ofd.FileName);


                if (lineas.Length < 2)
                    throw new Exception("Archivo vacío");



                DetectarDelimitador(lineas[0]);


                cabeceras =
                    lineas[0].Split(delimitador);




                LimpiarArchivos();



                GuardarConfiguracion(lineas[0]);



                using (FileStream fs =
                    new FileStream(rutaDatos,
                    FileMode.Create,
                    FileAccess.Write))
                using (StreamWriter swDatos =
                    new StreamWriter(fs))
                using (StreamWriter swIndice =
                    new StreamWriter(rutaIndice))
                {


                    int agregados = 0;


                    for (int i = 1; i < lineas.Length; i++)
                    {

                        if (string.IsNullOrWhiteSpace(lineas[i]))
                            continue;



                        string[] valores =
                            lineas[i].Split(delimitador);


                        string id =
                            valores[0].Trim();


                        if (id == "" ||
                            indiceEnMemoria.ContainsKey(id))
                            continue;



                        long pos = fs.Position;



                        swDatos.WriteLine(lineas[i]);


                        swDatos.Flush();



                        swIndice.WriteLine($"{id},{pos}");



                        indiceEnMemoria[id] = pos;



                        agregados++;

                    }



                    lstIndice.Items.AddRange(
                        indiceEnMemoria.Keys.ToArray());



                    MessageBox.Show(
                        "Importado: " + agregados);

                }



                ActualizarStatus();


            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.Message);

            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }




        //====================================================
        // BUSCAR
        //====================================================

        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {

            string filtro =
                txtBuscar.Text.ToLower();



            var resultado =
                indiceEnMemoria.Keys
                .Where(x =>
                x.ToLower().Contains(filtro))
                .ToArray();



            lstIndice.Items.Clear();


            lstIndice.Items.AddRange(resultado);

        }





        //====================================================
        // MOSTRAR DETALLE
        //====================================================

        private void lstIndice_SelectedIndexChanged(object sender, EventArgs e)
        {

            if (lstIndice.SelectedIndex == -1)
                return;



            string id =
                lstIndice.SelectedItem.ToString();



            MostrarRegistro(id);

        }




        private void MostrarRegistro(string id)
        {

            dgvDetalles.Rows.Clear();



            if (!indiceEnMemoria.ContainsKey(id))
                return;



            using (FileStream fs =
                new FileStream(rutaDatos,
                FileMode.Open))
            {

                fs.Seek(
                    indiceEnMemoria[id],
                    SeekOrigin.Begin);



                using (StreamReader sr =
                    new StreamReader(fs))
                {

                    string[] valores =
                        sr.ReadLine()
                        .Split(delimitador);



                    for (int i = 0;
                        i < cabeceras.Length;
                        i++)
                    {

                        string valor =
                            i < valores.Length
                            ? valores[i]
                            : "";


                        dgvDetalles.Rows.Add(
                            cabeceras[i],
                            valor);

                    }
                }
            }
        }




        //====================================================
        // GUARDAR
        //====================================================

        private void btnGuardar_Click(object sender, EventArgs e)
        {

            if (cabeceras == null)
                return;



            List<string> valores =
                new List<string>();



            foreach (DataGridViewRow row in dgvDetalles.Rows)
                valores.Add(
                    row.Cells[1].Value?.ToString()
                    ?? "");



            string id =
                valores[0];



            if (id == "")
                return;



            string linea =
                string.Join(delimitador.ToString(), valores);



            using (FileStream fs =
                new FileStream(rutaDatos,
                FileMode.Append))
            using (StreamWriter sw =
                new StreamWriter(fs))
            {

                long pos = fs.Position;



                sw.WriteLine(linea);



                sw.Flush();



                indiceEnMemoria[id] = pos;

            }



            GuardarIndice();



            RefrescarLista();



            ActualizarStatus();

        }




        //====================================================
        // ELIMINAR
        //====================================================

        private void btnEliminar_Click(object sender, EventArgs e)
        {

            if (lstIndice.SelectedIndex == -1)
                return;



            string id =
                lstIndice.SelectedItem.ToString();



            indiceEnMemoria.Remove(id);



            GuardarIndice();



            RefrescarLista();



            dgvDetalles.Rows.Clear();



            ActualizarStatus();

        }




        //====================================================
        // FUNCIONES AUXILIARES
        //====================================================

        private void GuardarIndice()
        {

            using (StreamWriter sw =
                new StreamWriter(rutaIndice))
            {

                foreach (var item in indiceEnMemoria)

                    sw.WriteLine(
                        $"{item.Key},{item.Value}");

            }
        }



        private void RefrescarLista()
        {

            lstIndice.Items.Clear();

            lstIndice.Items.AddRange(
                indiceEnMemoria.Keys.ToArray());

        }




        private void LimpiarArchivos()
        {

            if (File.Exists(rutaDatos))
                File.Delete(rutaDatos);


            if (File.Exists(rutaIndice))
                File.Delete(rutaIndice);


            if (File.Exists(rutaConfig))
                File.Delete(rutaConfig);



            indiceEnMemoria.Clear();

            dgvDetalles.Rows.Clear();

            lstIndice.Items.Clear();

        }




        private void GuardarConfiguracion(string linea)
        {

            File.WriteAllText(rutaConfig,delimitador +
                Environment.NewLine +
                linea);

        }




        private void DetectarDelimitador(string linea)
        {

            if (linea.Contains('\t'))

                delimitador = '\t';

            else if (linea.Contains(';'))

                delimitador = ';';

            else

                delimitador = ',';

        }




        private void ActualizarStatus()
        {

            if (!File.Exists(rutaDatos))
                return;



            lblStatus.Text =
                "Registros: " +
                indiceEnMemoria.Count +
                " Tamaño: " +
                new FileInfo(rutaDatos).Length / 1024
                + " KB";

        }

        private void button1_Click(object sender, EventArgs e)
        {

        }

        private void button2_Click(object sender, EventArgs e)
        {

        }
    }

    

}

