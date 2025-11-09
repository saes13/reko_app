using Firebase.Database;
using Firebase.Database.Query;
using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace REKO;

public partial class TriviaPage : ContentPage
{
    private List<TriviaQuestion> _allQuestions;
    private List<TriviaQuestion> _currentQuestions;
    private Random _random;
    private int _currentQuestionIndex;
    private int _score;
    private FirebaseClient _firebaseClient;

    private class TriviaQuestion
    {
        public string Category { get; set; }
        public string Question { get; set; }
        public List<string> Options { get; set; }
        public int CorrectAnswerIndex { get; set; }

        public TriviaQuestion(string category, string question, List<string> options, int correctAnswerIndex)
        {
            Category = category;
            Question = question;
            Options = options;
            CorrectAnswerIndex = correctAnswerIndex;
        }
    }

    public Color CategoryBackgroundColor { get; set; } = Color.FromArgb("#FFD700");
    public ImageSource CategoryImageSource { get; set; }

    public TriviaPage()
    {
        InitializeComponent();
        _random = new Random();
        _score = 0;
        _firebaseClient = new FirebaseClient("https://reko-app-default-rtdb.firebaseio.com/");
        SetupQuestions();
        BindingContext = this;
        LoadRandomCategoryAndQuestion();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        SaveTriviaStats();
    }

    private void SetupQuestions()
    {
        _allQuestions = new List<TriviaQuestion>
        {
            new TriviaQuestion("Geografía", "¿Cuál es el río más largo del mundo?", new List<string> { "Misisipi", "Amazonas", "Danubio", "Nilo" }, 3),
            new TriviaQuestion("Geografía", "¿Cuál es la montaña más alta del mundo?", new List<string> { "Kangchenjunga", "Monte Everest", "K2", "Lhotse" }, 1),
            new TriviaQuestion("Geografía", "¿Cuál es el país más grande del mundo?", new List<string> { "China", "Estados Unidos", "Canadá", "Rusia" }, 3),
            new TriviaQuestion("Geografía", "¿Cuál es el país más pequeño del mundo?", new List<string> { "Mónaco", "Liechtenstein", "Ciudad del Vaticano", "San Marino" }, 2),
            new TriviaQuestion("Geografía", "¿Cuál es el desierto más grande del mundo?", new List<string> { "Gobi", "Atacama", "Sahara", "Kalahari" }, 2),
            new TriviaQuestion("Geografía", "¿Cuál es la capital de Australia?", new List<string> { "Canberra", "Sídney", "Brisbane", "Melbourne" }, 0),
            new TriviaQuestion("Geografía", "¿En qué continente está Egipto?", new List<string> { "Oceanía", "Europa", "Asia", "África" }, 3),
            new TriviaQuestion("Geografía", "¿Cuál es el país con más habitantes del mundo?", new List<string> { "Indonesia", "Estados Unidos", "India", "China" }, 3),
            new TriviaQuestion("Geografía", "¿Qué océano es el más grande?", new List<string> { "Océano Atlántico", "Océano Índico", "Océano Ártico", "Océano Pacífico" }, 3),
            new TriviaQuestion("Geografía", "¿Qué cordillera atraviesa Sudamérica?", new List<string> { "Himalaya", "Andes", "Alpes", "Rocosas" }, 1),
            new TriviaQuestion("Geografía", "¿Cuál es la capital de Canadá?", new List<string> { "Ottawa", "Vancouver", "Toronto", "Montreal" }, 0),
            new TriviaQuestion("Geografía", "¿Cuál es el lago más grande del mundo?", new List<string> { "Lago Baikal", "Lago Victoria", "Lago Superior", "Lago Caspio" }, 3),
            new TriviaQuestion("Geografía", "¿Cuál es el país con más islas en el mundo?", new List<string> { "Filipinas", "Japón", "Suecia", "Indonesia" }, 2),
            new TriviaQuestion("Geografía", "¿Qué país tiene forma de bota?", new List<string> { "España", "Portugal", "Italia", "Grecia" }, 2),
            new TriviaQuestion("Geografía", "¿Cuál es la capital de Japón?", new List<string> { "Osaka", "Tokio", "Hiroshima", "Kioto" }, 1),
            new TriviaQuestion("Geografía", "¿Qué país es famoso por los fiordos?", new List<string> { "Noruega", "Suecia", "Islandia", "Dinamarca" }, 0),
            new TriviaQuestion("Geografía", "¿En qué continente está Chile?", new List<string> { "África", "Europa", "América del Sur", "Asia" }, 2),
            new TriviaQuestion("Geografía", "¿Cuál es el país más poblado de África?", new List<string> { "Sudáfrica", "Egipto", "Nigeria", "Etiopía" }, 2),
            new TriviaQuestion("Geografía", "¿Cuál es el país más extenso de Sudamérica?", new List<string> { "Perú", "Brasil", "Colombia", "Argentina" }, 1),
            new TriviaQuestion("Geografía", "¿Cuál es la capital de Turquía?", new List<string> { "Ankara", "Izmir", "Bursa", "Estambul" }, 0),
            new TriviaQuestion("Geografía", "¿Cuál es el río más largo del mundo?", new List<string> { "Amazonas", "Yangtsé", "Nilo", "Misisipi" }, 2),
            new TriviaQuestion("Geografía", "¿Cuál es la montaña más alta del mundo?", new List<string> { "Kangchenjunga", "Lhotse", "Monte Everest", "K2" }, 2),
            new TriviaQuestion("Geografía", "¿Cuál es el país más grande del mundo?", new List<string> { "China", "Canadá", "Rusia", "Estados Unidos" }, 2),
            new TriviaQuestion("Geografía", "¿Cuál es el país más pequeño del mundo?", new List<string> { "San Marino", "Ciudad del Vaticano", "Mónaco", "Liechtenstein" }, 1),
            new TriviaQuestion("Geografía", "¿Cuál es el desierto más grande del mundo?", new List<string> { "Atacama", "Kalahari", "Gobi", "Sahara" }, 3),
            new TriviaQuestion("Geografía", "¿Cuál es la capital de Australia?", new List<string> { "Canberra", "Melbourne", "Sídney", "Brisbane" }, 0),
            new TriviaQuestion("Geografía", "¿En qué continente está Egipto?", new List<string> { "Oceanía", "Asia", "Europa", "África" }, 3),
            new TriviaQuestion("Geografía", "¿Cuál es el país con más habitantes del mundo?", new List<string> { "Indonesia", "India", "Estados Unidos", "China" }, 3),
            new TriviaQuestion("Geografía", "¿Qué océano es el más grande?", new List<string> { "Océano Índico", "Océano Pacífico", "Océano Ártico", "Océano Atlántico" }, 1),
            new TriviaQuestion("Geografía", "¿Qué cordillera atraviesa Sudamérica?", new List<string> { "Alpes", "Himalaya", "Andes", "Rocosas" }, 2),
            new TriviaQuestion("Geografía", "¿Cuál es la capital de Canadá?", new List<string> { "Toronto", "Montreal", "Ottawa", "Vancouver" }, 2),
            new TriviaQuestion("Geografía", "¿Cuál es el lago más grande del mundo?", new List<string> { "Lago Caspio", "Lago Baikal", "Lago Victoria", "Lago Superior" }, 0),
            new TriviaQuestion("Geografía", "¿Cuál es el país con más islas en el mundo?", new List<string> { "Indonesia", "Suecia", "Japón", "Filipinas" }, 1),
            new TriviaQuestion("Geografía", "¿Qué país tiene forma de bota?", new List<string> { "Grecia", "España", "Portugal", "Italia" }, 3),
            new TriviaQuestion("Geografía", "¿Cuál es la capital de Japón?", new List<string> { "Kioto", "Tokio", "Osaka", "Hiroshima" }, 1),
            new TriviaQuestion("Geografía", "¿Qué país es famoso por los fiordos?", new List<string> { "Suecia", "Islandia", "Noruega", "Dinamarca" }, 2),
            new TriviaQuestion("Geografía", "¿En qué continente está Chile?", new List<string> { "América del Sur", "África", "Asia", "Europa" }, 0),
            new TriviaQuestion("Geografía", "¿Cuál es el país más poblado de África?", new List<string> { "Etiopía", "Nigeria", "Sudáfrica", "Egipto" }, 1),
            new TriviaQuestion("Geografía", "¿Cuál es el país más extenso de Sudamérica?", new List<string> { "Brasil", "Perú", "Argentina", "Colombia" }, 0),
            new TriviaQuestion("Geografía", "¿Cuál es la capital de Turquía?", new List<string> { "Bursa", "Izmir", "Estambul", "Ankara" }, 3),
            new TriviaQuestion("Geografía", "¿Cuál es el río más largo del mundo?", new List<string> { "Nilo", "Misisipi", "Yangtsé", "Amazonas" }, 0),
            new TriviaQuestion("Geografía", "¿Cuál es la montaña más alta del mundo?", new List<string> { "Monte Everest", "Lhotse", "Kangchenjunga", "K2" }, 0),
            new TriviaQuestion("Geografía", "¿Cuál es el país más grande del mundo?", new List<string> { "China", "Rusia", "Estados Unidos", "Canadá" }, 1),
            new TriviaQuestion("Geografía", "¿Cuál es el país más pequeño del mundo?", new List<string> { "San Marino", "Liechtenstein", "Mónaco", "Ciudad del Vaticano" }, 3),
            new TriviaQuestion("Geografía", "¿Cuál es el desierto más grande del mundo?", new List<string> { "Atacama", "Sahara", "Gobi", "Kalahari" }, 1),
            new TriviaQuestion("Geografía", "¿Cuál es la capital de Australia?", new List<string> { "Canberra", "Sídney", "Brisbane", "Melbourne" }, 0),
            new TriviaQuestion("Ciencia", "¿Quién formuló la teoría de la relatividad?", new List<string> { "Isaac Newton", "Albert Einstein", "Niels Bohr", "Galileo Galilei" }, 1),
            new TriviaQuestion("Ciencia", "¿Cuál es el planeta más grande del sistema solar?", new List<string> { "Saturno", "Júpiter", "Tierra", "Neptuno" }, 1),
            new TriviaQuestion("Ciencia", "¿Cuál es el símbolo químico del oro?", new List<string> { "Au", "Fe", "Pb", "Ag" }, 0),
            new TriviaQuestion("Ciencia", "¿Qué científico propuso las leyes del movimiento?", new List<string> { "Galileo Galilei", "Kepler", "Isaac Newton", "Albert Einstein" }, 2),
            new TriviaQuestion("Ciencia", "¿Cuál es la velocidad de la luz en el vacío?", new List<string> { "300,000 km/s", "30,000 km/s", "1,080 km/h", "150,000 km/s" }, 0),
            new TriviaQuestion("Ciencia", "¿Qué gas respiran los seres humanos para vivir?", new List<string> { "Oxígeno", "Hidrógeno", "Dióxido de carbono", "Nitrógeno" }, 0),
            new TriviaQuestion("Ciencia", "¿Qué órgano produce la insulina en el cuerpo humano?", new List<string> { "Páncreas", "Hígado", "Riñón", "Estómago" }, 0),
            new TriviaQuestion("Ciencia", "¿Qué científico descubrió la penicilina?", new List<string> { "Louis Pasteur", "Alexander Fleming", "Marie Curie", "Joseph Lister" }, 1),
            new TriviaQuestion("Ciencia", "¿Cuál es el metal más ligero?", new List<string> { "Litio", "Magnesio", "Aluminio", "Sodio" }, 0),
            new TriviaQuestion("Ciencia", "¿Qué planeta es conocido como el Planeta Rojo?", new List<string> { "Venus", "Marte", "Mercurio", "Júpiter" }, 1),
            new TriviaQuestion("Ciencia", "¿Cuál es la fórmula química del agua?", new List<string> { "NaCl", "H2O", "CO2", "O2" }, 1),
            new TriviaQuestion("Ciencia", "¿Qué científico enunció la teoría de la evolución?", new List<string> { "Charles Darwin", "Gregor Mendel", "Jean-Baptiste Lamarck", "Aristóteles" }, 0),
            new TriviaQuestion("Ciencia", "¿Qué vitamina produce el cuerpo al exponerse al sol?", new List<string> { "Vitamina C", "Vitamina D", "Vitamina A", "Vitamina B12" }, 1),
            new TriviaQuestion("Ciencia", "¿Cuál es el elemento químico más abundante en el universo?", new List<string> { "Hidrógeno", "Carbono", "Oxígeno", "Helio" }, 0),
            new TriviaQuestion("Ciencia", "¿Cuál es el hueso más largo del cuerpo humano?", new List<string> { "Tibia", "Húmero", "Fémur", "Radio" }, 2),
            new TriviaQuestion("Ciencia", "¿Quién fue el primero en observar células al microscopio?", new List<string> { "Charles Darwin", "Antonie van Leeuwenhoek", "Louis Pasteur", "Robert Hooke" }, 3),
            new TriviaQuestion("Ciencia", "¿Qué animal tiene tres corazones?", new List<string> { "Ballena", "Pulpo", "Cocodrilo", "Rana" }, 1),
            new TriviaQuestion("Ciencia", "¿Cuál es la distancia aproximada entre la Tierra y el Sol?", new List<string> { "300 millones de km", "150 millones de km", "1 millón de km", "15 millones de km" }, 1),
            new TriviaQuestion("Ciencia", "¿Cuál es el planeta más cercano al Sol?", new List<string> { "Venus", "Mercurio", "Marte", "Tierra" }, 1),
            new TriviaQuestion("Ciencia", "¿Qué científico es conocido como el padre de la genética?", new List<string> { "Louis Pasteur", "Gregor Mendel", "James Watson", "Charles Darwin" }, 1),
            new TriviaQuestion("Ciencia", "¿Quién formuló la teoría de la relatividad?", new List<string> { "Isaac Newton", "Albert Einstein", "Galileo Galilei", "Niels Bohr" }, 1),
            new TriviaQuestion("Ciencia", "¿Cuál es el planeta más grande del sistema solar?", new List<string> { "Neptuno", "Saturno", "Tierra", "Júpiter" }, 3),
            new TriviaQuestion("Ciencia", "¿Cuál es el símbolo químico del oro?", new List<string> { "Fe", "Ag", "Pb", "Au" }, 3),
            new TriviaQuestion("Ciencia", "¿Qué científico propuso las leyes del movimiento?", new List<string> { "Kepler", "Isaac Newton", "Galileo Galilei", "Albert Einstein" }, 1),
            new TriviaQuestion("Ciencia", "¿Cuál es la velocidad de la luz en el vacío?", new List<string> { "1,080 km/h", "150,000 km/s", "300,000 km/s", "30,000 km/s" }, 2),
            new TriviaQuestion("Ciencia", "¿Qué gas respiran los seres humanos para vivir?", new List<string> { "Hidrógeno", "Dióxido de carbono", "Nitrógeno", "Oxígeno" }, 3),
            new TriviaQuestion("Ciencia", "¿Qué órgano produce la insulina en el cuerpo humano?", new List<string> { "Estómago", "Hígado", "Páncreas", "Riñón" }, 2),
            new TriviaQuestion("Ciencia", "¿Qué científico descubrió la penicilina?", new List<string> { "Alexander Fleming", "Louis Pasteur", "Joseph Lister", "Marie Curie" }, 0),
            new TriviaQuestion("Ciencia", "¿Cuál es el metal más ligero?", new List<string> { "Aluminio", "Sodio", "Litio", "Magnesio" }, 2),
            new TriviaQuestion("Ciencia", "¿Qué planeta es conocido como el Planeta Rojo?", new List<string> { "Marte", "Venus", "Mercurio", "Júpiter" }, 0),
            new TriviaQuestion("Ciencia", "¿Cuál es la fórmula química del agua?", new List<string> { "H2O", "O2", "NaCl", "CO2" }, 0),
            new TriviaQuestion("Ciencia", "¿Qué científico enunció la teoría de la evolución?", new List<string> { "Aristóteles", "Gregor Mendel", "Jean-Baptiste Lamarck", "Charles Darwin" }, 3),
            new TriviaQuestion("Ciencia", "¿Qué vitamina produce el cuerpo al exponerse al sol?", new List<string> { "Vitamina C", "Vitamina B12", "Vitamina D", "Vitamina A" }, 2),
            new TriviaQuestion("Ciencia", "¿Cuál es el elemento químico más abundante en el universo?", new List<string> { "Helio", "Oxígeno", "Carbono", "Hidrógeno" }, 3),
            new TriviaQuestion("Ciencia", "¿Cuál es el hueso más largo del cuerpo humano?", new List<string> { "Radio", "Húmero", "Tibia", "Fémur" }, 3),
            new TriviaQuestion("Ciencia", "¿Quién fue el primero en observar células al microscopio?", new List<string> { "Robert Hooke", "Antonie van Leeuwenhoek", "Louis Pasteur", "Charles Darwin" }, 0),
            new TriviaQuestion("Ciencia", "¿Qué animal tiene tres corazones?", new List<string> { "Pulpo", "Ballena", "Rana", "Cocodrilo" }, 0),
            new TriviaQuestion("Ciencia", "¿Cuál es la distancia aproximada entre la Tierra y el Sol?", new List<string> { "15 millones de km", "150 millones de km", "1 millón de km", "300 millones de km" }, 1),
            new TriviaQuestion("Ciencia", "¿Cuál es el planeta más cercano al Sol?", new List<string> { "Mercurio", "Tierra", "Marte", "Venus" }, 0),
            new TriviaQuestion("Ciencia", "¿Qué científico es conocido como el padre de la genética?", new List<string> { "Charles Darwin", "Louis Pasteur", "Gregor Mendel", "James Watson" }, 2),
            new TriviaQuestion("Historia", "¿En qué año cayó el Imperio Romano de Occidente?", new List<string> { "632 d.C.", "476 d.C.", "410 d.C.", "1492 d.C." }, 1),
            new TriviaQuestion("Historia", "¿Quién fue el primer presidente de Estados Unidos?", new List<string> { "Abraham Lincoln", "Thomas Jefferson", "George Washington", "John Adams" }, 2),
            new TriviaQuestion("Historia", "¿Qué civilización construyó Machu Picchu?", new List<string> { "Los Toltecas", "Los Incas", "Los Mayas", "Los Aztecas" }, 1),
            new TriviaQuestion("Historia", "¿En qué año comenzó la Revolución Francesa?", new List<string> { "1776", "1848", "1789", "1812" }, 2),
            new TriviaQuestion("Historia", "¿Qué tratado puso fin a la Primera Guerra Mundial?", new List<string> { "Tratado de París", "Tratado de Utrecht", "Tratado de Versalles", "Tratado de Tordesillas" }, 2),
            new TriviaQuestion("Historia", "¿Quién fue el líder de la Revolución Cubana?", new List<string> { "Camilo Cienfuegos", "Fidel Castro", "Ernesto \"Che\" Guevara", "Raúl Castro" }, 1),
            new TriviaQuestion("Historia", "¿Qué país fue gobernado por los zares hasta 1917?", new List<string> { "Turquía", "Rusia", "Alemania", "Austria" }, 1),
            new TriviaQuestion("Historia", "¿Quién pintó la Capilla Sixtina?", new List<string> { "Donatello", "Leonardo da Vinci", "Miguel Ángel", "Rafael" }, 2),
            new TriviaQuestion("Historia", "¿En qué año comenzó la Segunda Guerra Mundial?", new List<string> { "1929", "1914", "1939", "1945" }, 2),
            new TriviaQuestion("Historia", "¿Qué emperador romano legalizó el cristianismo?", new List<string> { "Julio César", "Augusto", "Constantino", "Nerón" }, 2),
            new TriviaQuestion("Historia", "¿Dónde se firmó la Declaración de Independencia de EE.UU.?", new List<string> { "Boston", "Nueva York", "Filadelfia", "Washington D.C." }, 2),
            new TriviaQuestion("Historia", "¿Qué civilización usaba jeroglíficos como escritura?", new List<string> { "Fenicios", "Persas", "Mesopotámicos", "Egipcios" }, 3),
            new TriviaQuestion("Historia", "¿Quién fue el último faraón de Egipto?", new List<string> { "Tutankamón", "Nefertiti", "Cleopatra VII", "Ramsés II" }, 2),
            new TriviaQuestion("Historia", "¿En qué año llegó Cristóbal Colón a América?", new List<string> { "1521", "1453", "1492", "1500" }, 2),
            new TriviaQuestion("Historia", "¿Cuál fue la capital del Imperio Bizantino?", new List<string> { "Atenas", "Constantinopla", "Roma", "Alejandría" }, 1),
            new TriviaQuestion("Historia", "¿Quién proclamó el \"I have a dream\" en 1963?", new List<string> { "Nelson Mandela", "Malcolm X", "John F. Kennedy", "Martin Luther King Jr." }, 3),
            new TriviaQuestion("Historia", "¿En qué país comenzó la Revolución Industrial?", new List<string> { "Francia", "EE.UU.", "Inglaterra", "Alemania" }, 2),
            new TriviaQuestion("Historia", "¿Qué ciudad fue destruida por la erupción del Vesubio en el año 79?", new List<string> { "Roma", "Herculano", "Nápoles", "Pompeya" }, 3),
            new TriviaQuestion("Historia", "¿Quién fue el primer emperador romano?", new List<string> { "Nerón", "Trajano", "Julio César", "Augusto" }, 3),
            new TriviaQuestion("Historia", "¿Qué muralla separaba Alemania del Este y del Oeste?", new List<string> { "Muralla de Varsovia", "La Gran Muralla China", "El Muro de Adriano", "El Muro de Berlín" }, 3),
            new TriviaQuestion("Historia", "¿En qué año terminó la Segunda Guerra Mundial?", new List<string> { "1953", "1918", "1939", "1945" }, 3),
            new TriviaQuestion("Historia", "¿Qué líder encabezó la independencia de India?", new List<string> { "Subhas Chandra Bose", "Jawaharlal Nehru", "Mahatma Gandhi", "Indira Gandhi" }, 2),
            new TriviaQuestion("Historia", "¿Qué barco se hundió en 1912 tras chocar con un iceberg?", new List<string> { "Lusitania", "Britannic", "Queen Mary", "Titanic" }, 3),
            new TriviaQuestion("Historia", "¿Quién escribió 'El Príncipe' en 1513?", new List<string> { "Aristóteles", "Platón", "Francis Bacon", "Nicolás Maquiavelo" }, 3),
            new TriviaQuestion("Historia", "¿Qué civilización desarrolló la escritura cuneiforme?", new List<string> { "Romana", "Egipcia", "Griega", "Mesopotámica" }, 3),
            new TriviaQuestion("Historia", "¿Quién fue conocido como el 'Rey Sol'?", new List<string> { "Enrique VIII", "Carlos V", "Luis XVI", "Luis XIV" }, 3),
            new TriviaQuestion("Historia", "¿Qué país lanzó la primera bomba atómica?", new List<string> { "Japón", "Rusia", "Estados Unidos", "Alemania" }, 2),
            new TriviaQuestion("Historia", "¿Qué batalla marcó el fin de Napoleón en 1815?", new List<string> { "Borodinó", "Austerlitz", "Leipzig", "Waterloo" }, 3),
            new TriviaQuestion("Historia", "¿Qué revolución derrocó al zar Nicolás II?", new List<string> { "Revolución Francesa", "Revolución China", "Revolución Industrial", "Revolución Rusa de 1917" }, 3),
            new TriviaQuestion("Historia", "¿Quién descubrió la penicilina?", new List<string> { "Joseph Lister", "Louis Pasteur", "Marie Curie", "Alexander Fleming" }, 3),
            new TriviaQuestion("Historia", "¿Qué país fue invadido por Hitler en 1939?", new List<string> { "Checoslovaquia", "Francia", "Rusia", "Polonia" }, 3),
            new TriviaQuestion("Historia", "¿Quién fue conocido como 'El Libertador' en Sudamérica?", new List<string> { "Bernardo O'Higgins", "Francisco de Miranda", "José de San Martín", "Simón Bolívar" }, 3),
            new TriviaQuestion("Historia", "¿Cuál fue la primera civilización en América?", new List<string> { "Los Mayas", "Los Aztecas", "Los Incas", "Los Olmecas" }, 3),
            new TriviaQuestion("Historia", "¿Qué dinastía gobernó China durante la construcción de la Gran Muralla?", new List<string> { "Dinastía Ming", "Dinastía Tang", "Dinastía Han", "Dinastía Qin" }, 3),
            new TriviaQuestion("Historia", "¿En qué año comenzó la Guerra Fría?", new List<string> { "1961", "1918", "1939", "1947" }, 3),
            new TriviaQuestion("Historia", "¿Quién lideró a los mongoles en el siglo XIII?", new List<string> { "Atila", "Kublai Kan", "Tamerlán", "Gengis Kan" }, 3),
            new TriviaQuestion("Historia", "¿Qué país fue el primero en abolir la esclavitud?", new List<string> { "Brasil", "EE.UU.", "Inglaterra", "Haití" }, 3),
            new TriviaQuestion("Historia", "¿Qué reina británica fue hija de Enrique VIII y Ana Bolena?", new List<string> { "Catalina de Aragón", "María I", "Victoria", "Isabel I" }, 3),
            new TriviaQuestion("Historia", "¿Qué tratado dividió América entre España y Portugal?", new List<string> { "Tratado de París", "Tratado de Viena", "Tratado de Versalles", "Tratado de Tordesillas" }, 3),
            new TriviaQuestion("Historia", "¿En qué país se originaron los Juegos Olímpicos antiguos?", new List<string> { "Persia", "Roma", "Egipto", "Grecia" }, 3),
            new TriviaQuestion("Historia", "¿Qué guerra enfrentó a Atenas y Esparta?", new List<string> { "Guerra de Troya", "Guerras Púnicas", "Guerras Médicas", "Guerra del Peloponeso" }, 3),
            new TriviaQuestion("Historia", "¿Quién fue el primer hombre en pisar la Luna?", new List<string> { "John Glenn", "Buzz Aldrin", "Yuri Gagarin", "Neil Armstrong" }, 3),
            new TriviaQuestion("Historia", "¿Qué emperador inca fue capturado por Francisco Pizarro?", new List<string> { "Pachacútec", "Huáscar", "Manco Cápac", "Atahualpa" }, 3),
            new TriviaQuestion("Historia", "¿Qué documento limitó el poder del rey en Inglaterra en 1215?", new List<string> { "Petition of Right", "Acta de Unión", "Bill of Rights", "Carta Magna" }, 3),
            new TriviaQuestion("Historia", "¿Qué ciudad fue capital del Imperio Otomano?", new List<string> { "Bagdad", "Ankara", "Damasco", "Estambul" }, 3),
            new TriviaQuestion("Historia", "¿Quién fue el primer presidente de Sudáfrica elegido democráticamente?", new List<string> { "Jacob Zuma", "F.W. de Klerk", "Thabo Mbeki", "Nelson Mandela" }, 3),
            new TriviaQuestion("Historia", "¿Qué filósofo griego fue maestro de Alejandro Magno?", new List<string> { "Epicuro", "Sócrates", "Platón", "Aristóteles" }, 3),
            new TriviaQuestion("Historia", "¿Qué guerra se libró entre 1950 y 1953?", new List<string> { "Guerra del Golfo", "Primera Guerra Mundial", "Guerra de Vietnam", "Guerra de Corea" }, 3),
            new TriviaQuestion("Historia", "¿Qué presidente estadounidense abolió la esclavitud?", new List<string> { "Theodore Roosevelt", "Ulysses Grant", "George Washington", "Abraham Lincoln" }, 3),
            new TriviaQuestion("Historia", "¿En qué año se derrumbó la Unión Soviética?", new List<string> { "1979", "1995", "1989", "1991" }, 3),
            new TriviaQuestion("Historia", "¿En qué año cayó el Imperio Romano de Occidente?", new List<string> { "1492 d.C.", "632 d.C.", "410 d.C.", "476 d.C." }, 3),
            new TriviaQuestion("Deporte", "¿En qué país se originaron los Juegos Olímpicos antiguos?", new List<string> { "Persia", "Fenicia", "Roma", "Grecia", "Egipto" }, 3),
            new TriviaQuestion("Deporte", "¿En qué año se celebraron los primeros Juegos Olímpicos modernos?", new List<string> { "1912", "1888", "1920", "1896", "1900" }, 3),
            new TriviaQuestion("Deporte", "¿Qué selección ha ganado más Copas del Mundo de fútbol?", new List<string> { "Uruguay", "Argentina", "Italia", "Brasil", "Alemania" }, 3),
            new TriviaQuestion("Deporte", "¿Quién es conocido como 'El Rey del Fútbol'?", new List<string> { "Cristiano Ronaldo", "Ronaldinho", "Diego Maradona", "Pelé", "Lionel Messi" }, 3),
            new TriviaQuestion("Deporte", "¿En qué deporte se destacó Michael Jordan?", new List<string> { "Hockey", "Fútbol Americano", "Béisbol", "Baloncesto", "Atletismo" }, 3),
            new TriviaQuestion("Deporte", "¿Qué país ganó el Mundial de Fútbol en 2010?", new List<string> { "Brasil", "Alemania", "Italia", "España", "Países Bajos" }, 3),
            new TriviaQuestion("Deporte", "¿En qué ciudad se celebraron los Juegos Olímpicos de 2008?", new List<string> { "Río de Janeiro", "Atenas", "Sídney", "Pekín", "Londres" }, 3),
            new TriviaQuestion("Deporte", "¿Quién ganó más títulos de tenis de Grand Slam en la rama masculina?", new List<string> { "Andy Murray", "Rafael Nadal", "Pete Sampras", "Novak Djokovic", "Roger Federer" }, 3),
            new TriviaQuestion("Deporte", "¿Qué selección ganó la Copa América 2021?", new List<string> { "Colombia", "Uruguay", "Chile", "Argentina", "Brasil" }, 3),
            new TriviaQuestion("Deporte", "¿En qué deporte se usa el término 'home run'?", new List<string> { "Rugby", "Fútbol Americano", "Softbol", "Béisbol", "Críquet" }, 3),
            new TriviaQuestion("Deporte", "¿Qué boxeador fue apodado 'The Greatest'?", new List<string> { "George Foreman", "Joe Frazier", "Evander Holyfield", "Muhammad Ali", "Mike Tyson" }, 3),
            new TriviaQuestion("Deporte", "¿Qué selección organizó el Mundial de Fútbol 2014?", new List<string> { "Japón", "Rusia", "Sudáfrica", "Brasil", "Alemania" }, 3),
            new TriviaQuestion("Deporte", "¿En qué año ganó Argentina su primer Mundial de Fútbol?", new List<string> { "2014", "1990", "1930", "1978", "1986" }, 3),
            new TriviaQuestion("Deporte", "¿Quién es el máximo goleador histórico de los mundiales de fútbol?", new List<string> { "Ronaldo Nazário", "Cristiano Ronaldo", "Pelé", "Miroslav Klose", "Lionel Messi" }, 3),
            new TriviaQuestion("Deporte", "¿Qué país es el máximo ganador de medallas olímpicas?", new List<string> { "Alemania", "Reino Unido", "Rusia", "Estados Unidos", "China" }, 3),
            new TriviaQuestion("Deporte", "¿En qué ciudad se corrió la primera carrera de Fórmula 1 en 1950?", new List<string> { "Indianápolis", "Monza", "Mónaco", "Silverstone", "Spa-Francorchamps" }, 3),
            new TriviaQuestion("Deporte", "¿Qué nadador ganó 23 medallas de oro olímpicas?", new List<string> { "Alexander Popov", "Ryan Lochte", "Ian Thorpe", "Michael Phelps", "Mark Spitz" }, 3),
            new TriviaQuestion("Deporte", "¿Qué equipo ganó más títulos de la NBA?", new List<string> { "San Antonio Spurs", "Chicago Bulls", "Golden State Warriors", "Boston Celtics", "Los Angeles Lakers" }, 3),
            new TriviaQuestion("Deporte", "¿En qué país se inventó el rugby?", new List<string> { "Nueva Zelanda", "Sudáfrica", "Australia", "Inglaterra", "Gales" }, 3),
            new TriviaQuestion("Deporte", "¿Qué país ganó el primer Mundial de Fútbol en 1930?", new List<string> { "Francia", "Italia", "Brasil", "Uruguay", "Argentina" }, 3),
            new TriviaQuestion("Deporte", "¿En qué país se originaron los Juegos Olímpicos antiguos?", new List<string> { "Egipto", "Fenicia", "Persia", "Grecia", "Roma" }, 3),
            new TriviaQuestion("Deporte", "¿En qué año se celebraron los primeros Juegos Olímpicos modernos?", new List<string> { "1920", "1888", "1912", "1896", "1900" }, 3),
            new TriviaQuestion("Deporte", "¿Qué selección ha ganado más Copas del Mundo de fútbol?", new List<string> { "Argentina", "Alemania", "Uruguay", "Brasil", "Italia" }, 3),
            new TriviaQuestion("Deporte", "¿Quién es conocido como 'El Rey del Fútbol'?", new List<string> { "Lionel Messi", "Ronaldinho", "Cristiano Ronaldo", "Pelé", "Diego Maradona" }, 3),
            new TriviaQuestion("Deporte", "¿En qué deporte se destacó Michael Jordan?", new List<string> { "Atletismo", "Hockey", "Fútbol Americano", "Baloncesto", "Béisbol" }, 3),
            new TriviaQuestion("Deporte", "¿Qué país ganó el Mundial de Fútbol en 2010?", new List<string> { "Italia", "Países Bajos", "Brasil", "España", "Alemania" }, 3),
            new TriviaQuestion("Deporte", "¿En qué ciudad se celebraron los Juegos Olímpicos de 2008?", new List<string> { "Londres", "Sídney", "Atenas", "Pekín", "Río de Janeiro" }, 3),
            new TriviaQuestion("Deporte", "¿Quién ganó más títulos de tenis de Grand Slam en la rama masculina?", new List<string> { "Rafael Nadal", "Pete Sampras", "Andy Murray", "Novak Djokovic", "Roger Federer" }, 3),
            new TriviaQuestion("Deporte", "¿Qué selección ganó la Copa América 2021?", new List<string> { "Brasil", "Colombia", "Chile", "Argentina", "Uruguay" }, 3),
            new TriviaQuestion("Deporte", "¿En qué deporte se usa el término 'home run'?", new List<string> { "Softbol", "Críquet", "Rugby", "Béisbol", "Fútbol Americano" }, 3),
            new TriviaQuestion("Deporte", "¿Qué boxeador fue apodado 'The Greatest'?", new List<string> { "Mike Tyson", "Evander Holyfield", "George Foreman", "Muhammad Ali", "Joe Frazier" }, 3),
            new TriviaQuestion("Deporte", "¿Qué selección organizó el Mundial de Fútbol 2014?", new List<string> { "Alemania", "Japón", "Rusia", "Brasil", "Sudáfrica" }, 3),
            new TriviaQuestion("Deporte", "¿En qué año ganó Argentina su primer Mundial de Fútbol?", new List<string> { "1986", "1930", "2014", "1978", "1990" }, 3),
            new TriviaQuestion("Deporte", "¿Quién es el máximo goleador histórico de los mundiales de fútbol?", new List<string> { "Lionel Messi", "Pelé", "Cristiano Ronaldo", "Miroslav Klose", "Ronaldo Nazário" }, 3),
            new TriviaQuestion("Deporte", "¿Qué país es el máximo ganador de medallas olímpicas?", new List<string> { "China", "Reino Unido", "Alemania", "Estados Unidos", "Rusia" }, 3),
            new TriviaQuestion("Deporte", "¿En qué ciudad se corrió la primera carrera de Fórmula 1 en 1950?", new List<string> { "Spa-Francorchamps", "Mónaco", "Indianápolis", "Silverstone", "Monza" }, 3),
            new TriviaQuestion("Deporte", "¿Qué nadador ganó 23 medallas de oro olímpicas?", new List<string> { "Mark Spitz", "Ryan Lochte", "Alexander Popov", "Michael Phelps", "Ian Thorpe" }, 3),
            new TriviaQuestion("Deporte", "¿Qué equipo ganó más títulos de la NBA?", new List<string> { "Los Angeles Lakers", "Golden State Warriors", "San Antonio Spurs", "Boston Celtics", "Chicago Bulls" }, 3),
            new TriviaQuestion("Deporte", "¿En qué país se inventó el rugby?", new List<string> { "Gales", "Australia", "Nueva Zelanda", "Inglaterra", "Sudáfrica" }, 3),
            new TriviaQuestion("Deporte", "¿Qué país ganó el primer Mundial de Fútbol en 1930?", new List<string> { "Argentina", "Francia", "Italia", "Uruguay", "Brasil" }, 3),
            new TriviaQuestion("Deporte", "¿En qué país se originaron los Juegos Olímpicos antiguos?", new List<string> { "Roma", "Persia", "Fenicia", "Grecia", "Egipto" }, 3),
            new TriviaQuestion("Deporte", "¿En qué año se celebraron los primeros Juegos Olímpicos modernos?", new List<string> { "1900", "1920", "1912", "1896", "1888" }, 3),
            new TriviaQuestion("Deporte", "¿Qué selección ha ganado más Copas del Mundo de fútbol?", new List<string> { "Italia", "Uruguay", "Alemania", "Brasil", "Argentina" }, 3),
            new TriviaQuestion("Deporte", "¿Quién es conocido como 'El Rey del Fútbol'?", new List<string> { "Diego Maradona", "Lionel Messi", "Ronaldinho", "Pelé", "Cristiano Ronaldo" }, 3),
            new TriviaQuestion("Deporte", "¿En qué deporte se destacó Michael Jordan?", new List<string> { "Béisbol", "Atletismo", "Hockey", "Baloncesto", "Fútbol Americano" }, 3),
            new TriviaQuestion("Deporte", "¿Qué país ganó el Mundial de Fútbol en 2010?", new List<string> { "Países Bajos", "Italia", "Alemania", "España", "Brasil" }, 3),
            new TriviaQuestion("Deporte", "¿En qué ciudad se celebraron los Juegos Olímpicos de 2008?", new List<string> { "Atenas", "Río de Janeiro", "Sídney", "Pekín", "Londres" }, 3),
            new TriviaQuestion("Deporte", "¿Quién ganó más títulos de tenis de Grand Slam en la rama masculina?", new List<string> { "Roger Federer", "Pete Sampras", "Andy Murray", "Novak Djokovic", "Rafael Nadal" }, 3),
            new TriviaQuestion("Deporte", "¿Qué selección ganó la Copa América 2021?", new List<string> { "Uruguay", "Brasil", "Colombia", "Argentina", "Chile" }, 3),
            new TriviaQuestion("Deporte", "¿En qué deporte se usa el término 'home run'?", new List<string> { "Fútbol Americano", "Rugby", "Críquet", "Béisbol", "Softbol" }, 3),
            new TriviaQuestion("Deporte", "¿Qué boxeador fue apodado 'The Greatest'?", new List<string> { "Joe Frazier", "Mike Tyson", "Evander Holyfield", "Muhammad Ali", "George Foreman" }, 3),
            new TriviaQuestion("Deporte", "¿Qué selección organizó el Mundial de Fútbol 2014?", new List<string> { "Rusia", "Alemania", "Sudáfrica", "Brasil", "Japón" }, 3),
            new TriviaQuestion("Deporte", "¿En qué año ganó Argentina su primer Mundial de Fútbol?", new List<string> { "1990", "2014", "1986", "1978", "1930" }, 3)
        };
        _currentQuestions = new List<TriviaQuestion>(_allQuestions);
    }

    private void LoadRandomCategoryAndQuestion()
    {
        if (_currentQuestions.Count == 0)
        {
            //DisplayAlert("Fin del Juego", $"¡Juego terminado! Tu puntuación: {_score}/{_allQuestions.Count}", "OK");
            _currentQuestions = new List<TriviaQuestion>(_allQuestions);
            _score = 0;
        }

        var categories = _currentQuestions.Select(q => q.Category).Distinct().ToList();
        if (categories.Count == 0) return;

        string randomCategory = categories[_random.Next(categories.Count)];
        _currentQuestions = _currentQuestions.Where(q => q.Category == randomCategory).ToList();

        if (_currentQuestions.Count == 0)
        {
            _currentQuestions = new List<TriviaQuestion>(_allQuestions.Where(q => q.Category == randomCategory));
        }

        _currentQuestionIndex = _random.Next(_currentQuestions.Count);
        var question = _currentQuestions[_currentQuestionIndex];

        QuestionLabel.Text = question.Question;
        Option1Button.Text = question.Options[0];
        Option2Button.Text = question.Options[1];
        Option3Button.Text = question.Options[2];
        Option4Button.Text = question.Options[3];

        Option1Button.BackgroundColor = Color.FromArgb("#FFFFFF");
        Option2Button.BackgroundColor = Color.FromArgb("#FFFFFF");
        Option3Button.BackgroundColor = Color.FromArgb("#FFFFFF");
        Option4Button.BackgroundColor = Color.FromArgb("#FFFFFF");
        NextButton.IsVisible = false;

        UpdateBackgroundColor(randomCategory);
        UpdateCategoryImage(randomCategory);
        _currentQuestions.RemoveAt(_currentQuestionIndex);
    }

    private void UpdateBackgroundColor(string category)
    {
        switch (category)
        {
            case "Geografía": CategoryBackgroundColor = Color.FromArgb("#FEAA24"); break;
            case "Ciencia": CategoryBackgroundColor = Color.FromArgb("#42B6AB"); break;
            case "Historia": CategoryBackgroundColor = Color.FromArgb("#FFB327"); break;
            case "Deportes": CategoryBackgroundColor = Color.FromArgb("#5CB8B3"); break;
            default: CategoryBackgroundColor = Color.FromArgb("#5CB8B3"); break;
        }
        OnPropertyChanged(nameof(CategoryBackgroundColor));
    }

    private void UpdateCategoryImage(string category)
    {
        switch (category)
        {
            case "Geografía": CategoryImageSource = ImageSource.FromFile("reko_geografia.png"); break;
            case "Ciencia": CategoryImageSource = ImageSource.FromFile("reko_ciencia.png"); break;
            case "Historia": CategoryImageSource = ImageSource.FromFile("reko_historia.png"); break;
            case "Deportes": CategoryImageSource = ImageSource.FromFile("reko_deporte.png"); break;
            default: CategoryImageSource = ImageSource.FromFile("reko_arte.png"); break;
        }
        OnPropertyChanged(nameof(CategoryImageSource));
    }

    private void OnOptionClicked(object sender, EventArgs e)
    {
        if (sender is Button button)
        {
            var question = _currentQuestions[_currentQuestionIndex];
            int selectedIndex = -1;

            if (button == Option1Button) selectedIndex = 0;
            else if (button == Option2Button) selectedIndex = 1;
            else if (button == Option3Button) selectedIndex = 2;
            else if (button == Option4Button) selectedIndex = 3;

            if (selectedIndex >= 0 && selectedIndex < question.Options.Count)
            {
                if (selectedIndex == question.CorrectAnswerIndex)
                {
                    button.BackgroundColor = Color.FromArgb("#90EE90");
                    _score++;
                }
                else
                {
                    button.BackgroundColor = Color.FromArgb("#F08080");
                    if (question.CorrectAnswerIndex == 0) Option1Button.BackgroundColor = Color.FromArgb("#90EE90");
                    else if (question.CorrectAnswerIndex == 1) Option2Button.BackgroundColor = Color.FromArgb("#90EE90");
                    else if (question.CorrectAnswerIndex == 2) Option3Button.BackgroundColor = Color.FromArgb("#90EE90");
                    else if (question.CorrectAnswerIndex == 3) Option4Button.BackgroundColor = Color.FromArgb("#90EE90");
                }
                NextButton.IsVisible = true;
            }
        }
    }

    private void OnNextClicked(object sender, EventArgs e)
    {
        if (_currentQuestions.Count > 0 && _currentQuestionIndex >= 0 && _currentQuestionIndex < _currentQuestions.Count)
        {
            _currentQuestions.RemoveAt(_currentQuestionIndex);
        }
        LoadRandomCategoryAndQuestion();
    }

    private async void SaveTriviaStats()
    {
        try
        {
            int userId = Preferences.Default.Get("UserId", 0);
            if (userId == 0) return;

            var triviaStats = new
            {
                Date = DateTime.Now,
                Score = _score,
                TotalQuestions = _allQuestions.Count,
                Percentage = (_score * 100.0) / _allQuestions.Count
            };

            await _firebaseClient
                .Child("users")
                .Child(userId.ToString())
                .Child("triviaStats")
                .PostAsync(triviaStats);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error guardando estadísticas en Firebase: {ex.Message}");
        }
    }

    private async void OnSaveAndExitClicked(object sender, EventArgs e)
    {
        SaveTriviaStats();
        await Navigation.PopAsync();
    }

    private async void OnHomeIconTapped(object sender, EventArgs e) => await Navigation.PushAsync(new HomePage());
    private async void IrAEstablecerEnfoque(object sender, EventArgs e) => await Navigation.PushAsync(new EstablecerEnfoquePage());
    private async void IrAMinijuegos(object sender, EventArgs e) => await Navigation.PushAsync(new MinijuegosPage());
    private async void IrAAprender(object sender, EventArgs e) => await Navigation.PushAsync(new AprenderPage());
    private async void IrAMisEstadisticas(object sender, EventArgs e) => await Navigation.PushAsync(new EstadisticasPage());
    private async Task OnFabPlusTapped(object sender, TappedEventArgs e) => await Navigation.PushAsync(new SuperFocusPage());
    private async Task IrAMiPerfil(object sender, TappedEventArgs e) => await Navigation.PushAsync(new PerfilPage());
}