using recibosconsulta.Models;
namespace recibosconsulta.Data;

// Colección ficticia inmutable; no ejecuta SQL ni escribe datos.
// Cada recibo coincide con un expediente (administrado) de la data de FastAPI.
public sealed class LocalReciboRepository : IReciboRepository
{
    private enum Tramite { Nueva, Duplicado, Revalidacion, EvaluacionTeorica, EvaluacionPractica }
    private enum Categoria { BIIB, BIIC }

    // ÚNICO lugar donde se define el TUPA y el monto de cada trámite + categoría.
    // Debe declararse ANTES de Datos (los campos estáticos se inicializan en orden).
    private static readonly Dictionary<(Tramite, Categoria), (int IdTupa, decimal Monto)> Tupas = new()
    {
        [(Tramite.Nueva, Categoria.BIIB)] = (2372, 38.40m), // Licencia Nueva - B-IIB
        [(Tramite.Nueva, Categoria.BIIC)] = (3243, 45.00m), // Licencia Nueva - B-IIC
        [(Tramite.Duplicado, Categoria.BIIB)] = (2695, 25.00m), // Duplicado      - B-IIB
        [(Tramite.Duplicado, Categoria.BIIC)] = (2695, 25.00m), // Duplicado      - B-IIC
        [(Tramite.Revalidacion, Categoria.BIIB)] = (2709, 30.00m), // Revalidación   - B-IIB
        [(Tramite.Revalidacion, Categoria.BIIC)] = (2709, 30.00m), // Revalidación   - B-IIC
        // Evaluaciones: usan el MISMO TUPA de la licencia de su categoría (un recibo habilita 3 intentos).
        [(Tramite.EvaluacionTeorica, Categoria.BIIB)] = (2372, 20.00m), // Evaluación teórica  - B-IIB
        [(Tramite.EvaluacionTeorica, Categoria.BIIC)] = (3243, 20.00m), // Evaluación teórica  - B-IIC
        [(Tramite.EvaluacionPractica, Categoria.BIIB)] = (2372, 35.00m), // Evaluación práctica - B-IIB
        [(Tramite.EvaluacionPractica, Categoria.BIIC)] = (3243, 35.00m), // Evaluación práctica - B-IIC
    };

    private static string NombreTramite(Tramite tramite, Categoria categoria)
    {
        string cat = categoria == Categoria.BIIB ? "B-IIB" : "B-IIC";
        return tramite switch
        {
            Tramite.Nueva => $"Licencia nueva {cat}",
            Tramite.Duplicado => "Duplicado",
            Tramite.Revalidacion => "Revalidación",
            Tramite.EvaluacionTeorica => $"Evaluación teórica {cat}",
            Tramite.EvaluacionPractica => $"Evaluación práctica {cat}",
            _ => "-",
        };
    }

    // Intentos que habilita un recibo de evaluación.
    private const int IntentosEvaluacion = 3;

    private static (int Tupa, string Nombre, Recibo Recibo) R(
        string numeroRecibo, int anio, int mes, int dia,
        Tramite tramite, Categoria categoria,
        string dni, string nombre, string concepto)
    {
        var (idTupa, monto) = Tupas[(tramite, categoria)];
        int cantidad = tramite is Tramite.EvaluacionTeorica or Tramite.EvaluacionPractica
            ? IntentosEvaluacion
            : 1;
        Recibo recibo = new(numeroRecibo, new(anio, mes, dia), dni, monto, cantidad, "ACTIVO", nombre, concepto);
        return (idTupa, NombreTramite(tramite, categoria), recibo);
    }

    //    N° recibo   fecha (recepción)  trámite               categoría        DNI         nombre                     concepto (asunto)
    private static readonly (int Tupa, string Nombre, Recibo Recibo)[] Datos =
    [
        R("9000001", 2026,  1, 15, Tramite.Nueva,        Categoria.BIIB, "74125896", "QUISPE MAMANI CARLOS ALBERTO", "SOLICITUD DE LICENCIA NUEVA CLASE B"), // Exp. 000001001 (asunto ambiguo, se asumió B-IIB)
        R("9000002", 2026,  2,  3, Tramite.Revalidacion, Categoria.BIIB, "70451236", "FLORES HUAMANI MARIA ELENA", "SOLICITUD DE REVALIDACION DE LICENCIA CLASE B-IIB"), // Exp. 000001002
        R("9000003", 2026,  2, 18, Tramite.Duplicado,    Categoria.BIIB, "45879632", "ROJAS CONDORI LUIS MIGUEL", "SOLICITUD DE DUPLICADO DE LICENCIA CLASE B-IIB"), // Exp. 000001003
        R("9000004", 2026,  3, 10, Tramite.Nueva,        Categoria.BIIB, "71589642", "PAREDES VILCA ANA SOFIA", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIB"), // Exp. 000001004
        R("9000005", 2026,  4, 22, Tramite.Nueva,        Categoria.BIIC, "41852369", "CHAVEZ SALAS JORGE ANDRES", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIC"), // Exp. 000001005
        R("9000006", 2026,  5,  9, Tramite.Revalidacion, Categoria.BIIC, "76543218", "TORRES MEDINA DIANA CAROLINA", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001006
        R("9000007", 2026,  5, 14, Tramite.Nueva,        Categoria.BIIB, "72145896", "MAMANI COAQUIRA FERNANDO JOSE", "SOLICITUD DE LICENCIA NUEVA CLASE B-IIB"), // Exp. 000001007
        R("9000008", 2026,  5, 20, Tramite.Duplicado,    Categoria.BIIB, "70896541", "APAZA TICONA ROSA MARIBEL", "SOLICITUD DE DUPLICADO DE LICENCIA CLASE B-IIB-IIB"), // Exp. 000001008
        R("9000009", 2026,  5, 27, Tramite.Revalidacion, Categoria.BIIB, "45123698", "HUANCA QUISPE MIGUEL ANGEL", "SOLICITUD DE REVALIDACION DE LICENCIA CLASE B-IIB-IIB"), // Exp. 000001009
        R("9000010", 2026,  6,  2, Tramite.Nueva,        Categoria.BIIB, "76321459", "CONDORI LAURA PATRICIA ELIZABETH", "SOLICITUD DE LICENCIA NUEVA CLASE B"), // Exp. 000001010 (asunto ambiguo, se asumió B-IIB)
        R("9000011", 2026,  6,  8, Tramite.Nueva,        Categoria.BIIB, "41236598", "VILCA PACHECO JOSE LUIS", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIB"), // Exp. 000001011
        R("9000012", 2026,  6, 15, Tramite.Duplicado,    Categoria.BIIB, "70123457", "SALAS GUTIERREZ KAREN LUCIA", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001012
        R("9000013", 2026,  6, 19, Tramite.Nueva,        Categoria.BIIC, "72589634", "MEDINA ESPINOZA RICARDO DANIEL", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIC"), // Exp. 000001013
        R("9000014", 2026,  6, 24, Tramite.Revalidacion, Categoria.BIIC, "75896231", "COAQUIRA MAMANI LILIANA BEATRIZ", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001014
        R("9000015", 2026,  6, 30, Tramite.Nueva,        Categoria.BIIB, "41785296", "TICONA APAZA EDWIN GONZALO", "SOLICITUD DE LICENCIA NUEVA CLASE B-IIBI"), // Exp. 000001015 (asunto ambiguo, se asumió B-IIB)
        R("9000016", 2026,  7,  3, Tramite.Duplicado,    Categoria.BIIB, "76458912", "QUISPE HUANCA STEFANY NICOLE", "SOLICITUD DE DUPLICADO DE LICENCIA CLASE B-IIB-IIBI"), // Exp. 000001016 (asunto ambiguo, se asumió B-IIB)
        R("9000017", 2026,  7,  7, Tramite.Revalidacion, Categoria.BIIB, "45963217", "LAURA CONDORI OSCAR EDUARDO", "SOLICITUD DE REVALIDACION DE LICENCIA CLASE B-IIB-IIBI"), // Exp. 000001017 (asunto ambiguo, se asumió B-IIB)
        R("9000018", 2026,  7, 10, Tramite.Nueva,        Categoria.BIIB, "70654123", "PACHECO VILCA GABRIELA ISABEL", "SOLICITUD DE LICENCIA NUEVA CLASE B"), // Exp. 000001018 (asunto ambiguo, se asumió B-IIB)
        R("9000019", 2026,  7, 13, Tramite.Duplicado,    Categoria.BIIB, "72896541", "GUTIERREZ SALAS ALEXANDER JAVIER", "SOLICITUD DE DUPLICADO DE LICENCIA CLASE B-IIB"), // Exp. 000001019
        R("9000020", 2026,  7, 16, Tramite.Nueva,        Categoria.BIIB, "76123489", "ESPINOZA MEDINA VALERIA FERNANDA", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIB"), // Exp. 000001020
        R("9000021", 2026,  7, 19, Tramite.Revalidacion, Categoria.BIIB, "41569823", "MAMANI COAQUIRA BRAYAN ANTONIO", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001021
        R("9000022", 2026,  7, 22, Tramite.Nueva,        Categoria.BIIC, "75236981", "APAZA TICONA NATALY XIMENA", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIC"), // Exp. 000001022
        R("9000023", 2026,  7, 25, Tramite.Duplicado,    Categoria.BIIC, "70985632", "HUANCA QUISPE DIEGO ALONSO", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001023
        R("9000024", 2026,  7, 28, Tramite.Nueva,        Categoria.BIIB, "72457896", "CONDORI LAURA CAMILA ALEJANDRA", "SOLICITUD DE LICENCIA NUEVA CLASE B-IIB"), // Exp. 000001024
        R("9000025", 2026,  7, 31, Tramite.Revalidacion, Categoria.BIIB, "76589214", "VILCA PACHECO ANDRES FELIPE", "SOLICITUD DE REVALIDACION DE LICENCIA CLASE B-IIB-IIB"), // Exp. 000001025
        R("9000026", 2026,  8,  3, Tramite.Nueva,        Categoria.BIIB, "41326587", "SALAS GUTIERREZ MELISSA JHOANA", "SOLICITUD DE LICENCIA NUEVA CLASE B-IIBI"), // Exp. 000001026 (asunto ambiguo, se asumió B-IIB)
        R("9000027", 2026,  8,  5, Tramite.Nueva,        Categoria.BIIB, "53321819", "QUISPE CONDORI CARLOS ALBERTO", "SOLICITUD DE LICENCIA NUEVA CLASE B"), // Exp. 000001027 (asunto ambiguo, se asumió B-IIB)
        R("9000028", 2026,  8,  7, Tramite.Revalidacion, Categoria.BIIB, "73389083", "MAMANI CHAVEZ MARIA ELENA", "SOLICITUD DE REVALIDACION DE LICENCIA CLASE B-IIB"), // Exp. 000001028
        R("9000029", 2026,  8, 10, Tramite.Duplicado,    Categoria.BIIB, "69402654", "FLORES MEDINA LUIS MIGUEL", "SOLICITUD DE DUPLICADO DE LICENCIA CLASE B-IIB"), // Exp. 000001029
        R("9000030", 2026,  8, 12, Tramite.Nueva,        Categoria.BIIB, "51161559", "HUAMANI APAZA ANA SOFIA", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIB"), // Exp. 000001030
        R("9000031", 2026,  8, 14, Tramite.Nueva,        Categoria.BIIC, "68161849", "ROJAS LAURA JORGE ANDRES", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIC"), // Exp. 000001031
        R("9000032", 2026,  8, 17, Tramite.Revalidacion, Categoria.BIIC, "70341316", "CONDORI PACHECO DIANA CAROLINA", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001032
        R("9000033", 2026,  8, 19, Tramite.Nueva,        Categoria.BIIB, "52553419", "PAREDES FLORES FERNANDO JOSE", "SOLICITUD DE LICENCIA NUEVA CLASE B-IIB"), // Exp. 000001033
        R("9000034", 2026,  8, 21, Tramite.Duplicado,    Categoria.BIIB, "42764835", "VILCA CONDORI ROSA MARIBEL", "SOLICITUD DE DUPLICADO DE LICENCIA CLASE B-IIB-IIB"), // Exp. 000001034
        R("9000035", 2026,  8, 24, Tramite.Revalidacion, Categoria.BIIB, "75641395", "CHAVEZ CHAVEZ MIGUEL ANGEL", "SOLICITUD DE REVALIDACION DE LICENCIA CLASE B-IIB-IIB"), // Exp. 000001035
        R("9000036", 2026,  8, 26, Tramite.Duplicado,    Categoria.BIIB, "67242388", "SALAS MEDINA PATRICIA ELIZABETH", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001036
        R("9000037", 2026,  8, 28, Tramite.Nueva,        Categoria.BIIB, "69653287", "TORRES APAZA JOSE LUIS", "SOLICITUD DE LICENCIA NUEVA CLASE B-IIBI"), // Exp. 000001037 (asunto ambiguo, se asumió B-IIB)
        R("9000038", 2026,  8, 31, Tramite.Duplicado,    Categoria.BIIB, "72269166", "MEDINA LAURA KAREN LUCIA", "SOLICITUD DE DUPLICADO DE LICENCIA CLASE B-IIB-IIBI"), // Exp. 000001038 (asunto ambiguo, se asumió B-IIB)
        R("9000039", 2026,  9,  1, Tramite.Revalidacion, Categoria.BIIB, "71845146", "MAMANI PACHECO RICARDO DANIEL", "SOLICITUD DE REVALIDACION DE LICENCIA CLASE B-IIB-IIBI"), // Exp. 000001039 (asunto ambiguo, se asumió B-IIB)
        R("9000040", 2026,  9,  3, Tramite.Nueva,        Categoria.BIIB, "58281489", "COAQUIRA FLORES LILIANA BEATRIZ", "SOLICITUD DE LICENCIA NUEVA CLASE B"), // Exp. 000001040 (asunto ambiguo, se asumió B-IIB)
        R("9000041", 2026,  9,  5, Tramite.Revalidacion, Categoria.BIIB, "48809570", "APAZA CONDORI EDWIN GONZALO", "SOLICITUD DE REVALIDACION DE LICENCIA CLASE B-IIB"), // Exp. 000001041
        R("9000042", 2026,  9,  8, Tramite.Duplicado,    Categoria.BIIB, "53039117", "TICONA CHAVEZ STEFANY NICOLE", "SOLICITUD DE DUPLICADO DE LICENCIA CLASE B-IIB"), // Exp. 000001042
        R("9000043", 2026,  9, 10, Tramite.Nueva,        Categoria.BIIB, "42782489", "HUANCA MEDINA OSCAR EDUARDO", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIB"), // Exp. 000001043
        R("9000044", 2026,  9, 12, Tramite.Nueva,        Categoria.BIIC, "44657871", "LAURA APAZA GABRIELA ISABEL", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIC"), // Exp. 000001044
        R("9000045", 2026,  9, 15, Tramite.Revalidacion, Categoria.BIIC, "50983930", "GUTIERREZ LAURA ALEXANDER JAVIER", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001045
        R("9000046", 2026,  9, 17, Tramite.Nueva,        Categoria.BIIB, "73105183", "ESPINOZA PACHECO VALERIA FERNANDA", "SOLICITUD DE LICENCIA NUEVA CLASE B-IIB"), // Exp. 000001046
        R("9000047", 2026,  9, 19, Tramite.Duplicado,    Categoria.BIIB, "48299737", "PACHECO FLORES BRAYAN ANTONIO", "SOLICITUD DE DUPLICADO DE LICENCIA CLASE B-IIB-IIB"), // Exp. 000001047
        R("9000048", 2026,  9, 22, Tramite.Revalidacion, Categoria.BIIB, "76566701", "QUISPE CONDORI NATALY XIMENA", "SOLICITUD DE REVALIDACION DE LICENCIA CLASE B-IIB-IIB"), // Exp. 000001048
        R("9000049", 2026,  9, 24, Tramite.Duplicado,    Categoria.BIIB, "51333872", "MAMANI CHAVEZ DIEGO ALONSO", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001049
        R("9000050", 2026,  9, 26, Tramite.Nueva,        Categoria.BIIB, "63178108", "FLORES MEDINA CAMILA ALEJANDRA", "SOLICITUD DE LICENCIA NUEVA CLASE B-IIBI"), // Exp. 000001050 (asunto ambiguo, se asumió B-IIB)
        R("9000051", 2026,  9, 28, Tramite.Duplicado,    Categoria.BIIB, "42677360", "HUAMANI APAZA ANDRES FELIPE", "SOLICITUD DE DUPLICADO DE LICENCIA CLASE B-IIB-IIBI"), // Exp. 000001051 (asunto ambiguo, se asumió B-IIB)
        R("9000052", 2026,  9, 30, Tramite.Revalidacion, Categoria.BIIB, "64746872", "ROJAS LAURA MELISSA JHOANA", "SOLICITUD DE REVALIDACION DE LICENCIA CLASE B-IIB-IIBI"), // Exp. 000001052 (asunto ambiguo, se asumió B-IIB)
        R("9000053", 2026, 10,  2, Tramite.Nueva,        Categoria.BIIB, "79805009", "CONDORI PACHECO YESSICA PAOLA", "SOLICITUD DE LICENCIA NUEVA CLASE B"), // Exp. 000001053 (asunto ambiguo, se asumió B-IIB)
        R("9000054", 2026, 10,  4, Tramite.Revalidacion, Categoria.BIIB, "40812191", "PAREDES FLORES RENZO ALEJANDRO", "SOLICITUD DE REVALIDACION DE LICENCIA CLASE B-IIB"), // Exp. 000001054
        R("9000055", 2026, 10,  6, Tramite.Duplicado,    Categoria.BIIB, "49909169", "VILCA CONDORI CLAUDIA MILAGROS", "SOLICITUD DE DUPLICADO DE LICENCIA CLASE B-IIB"), // Exp. 000001055
        R("9000056", 2026, 10,  8, Tramite.Nueva,        Categoria.BIIB, "53534624", "CHAVEZ CHAVEZ HECTOR FABIAN", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIB"), // Exp. 000001056
        R("9000057", 2026, 10, 10, Tramite.Revalidacion, Categoria.BIIB, "71548963", "SALAS HUAMANI MARCO ANTONIO", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001057
        R("9000058", 2026, 10, 12, Tramite.Nueva,        Categoria.BIIB, "75214839", "MEDINA TICONA FIORELLA ANDREA", "SOLICITUD DE LICENCIA NUEVA CLASE B"), // Exp. 000001058 (asunto ambiguo, se asumió B-IIB)
        R("9000059", 2026, 10, 14, Tramite.Duplicado,    Categoria.BIIB, "43698521", "GUTIERREZ ESPINOZA CESAR AUGUSTO", "SOLICITUD DE DUPLICADO DE LICENCIA CLASE B-IIB"), // Exp. 000001059
        R("9000060", 2026, 10, 16, Tramite.Nueva,        Categoria.BIIC, "70369852", "COAQUIRA VILCA XIMENA ALEXANDRA", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIC"), // Exp. 000001060
        R("9000061", 2026, 10, 19, Tramite.Revalidacion, Categoria.BIIC, "41597326", "APAZA ROJAS FRANK DAVID", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001061
        R("9000062", 2026, 10, 21, Tramite.Nueva,        Categoria.BIIB, "76852149", "PACHECO QUISPE SHEYLA MICAELA", "SOLICITUD DE LICENCIA NUEVA CLASE B-IIB"), // Exp. 000001062
        R("9000063", 2026, 10, 23, Tramite.Duplicado,    Categoria.BIIB, "48521736", "HUAMANI MAMANI ALVARO SEBASTIAN", "SOLICITUD DE DUPLICADO DE LICENCIA CLASE B-IIB-IIB"), // Exp. 000001063
        R("9000064", 2026, 10, 25, Tramite.Revalidacion, Categoria.BIIB, "72963158", "CONDORI FLORES ANGIE VANESSA", "SOLICITUD DE REVALIDACION DE LICENCIA CLASE B-IIB-IIB"), // Exp. 000001064
        R("9000065", 2026, 10, 27, Tramite.Nueva,        Categoria.BIIB, "45268971", "LAURA CHAVEZ BRUNO ADRIAN", "SOLICITUD DE LICENCIA NUEVA CLASE B"), // Exp. 000001065 (asunto ambiguo, se asumió B-IIB)
        R("9000066", 2026, 10, 29, Tramite.Duplicado,    Categoria.BIIB, "79147582", "ESPINOZA TICONA DAYANA LUCERO", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001066
        R("9000067", 2026, 11,  1, Tramite.Nueva,        Categoria.BIIB, "71234567", "RAMOS QUISPE MARIO ENRIQUE", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIB"), // Exp. 000001067
        R("9000068", 2026, 11,  2, Tramite.Revalidacion, Categoria.BIIB, "72345678", "MENDOZA MAMANI ELENA SOFIA", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001068
        R("9000069", 2026, 11,  3, Tramite.Duplicado,    Categoria.BIIC, "73456789", "CASTILLO CONDORI JUAN CARLOS", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001069
        R("9000070", 2026, 11,  4, Tramite.Nueva,        Categoria.BIIB, "74567890", "RODRIGUEZ APAZA PAOLA ANDREA", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIB"), // Exp. 000001070
        R("9000071", 2026, 11,  5, Tramite.Revalidacion, Categoria.BIIC, "75678901", "MORALES HUAMANI LUIS FERNANDO", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001071
        R("9000072", 2026, 11,  6, Tramite.Duplicado,    Categoria.BIIB, "71234567", "RAMOS QUISPE MARIO ENRIQUE", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001072
        R("9000073", 2026, 11,  7, Tramite.Duplicado,    Categoria.BIIB, "72345678", "MENDOZA MAMANI ELENA SOFIA", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001073
        R("9000074", 2026, 11,  8, Tramite.Revalidacion, Categoria.BIIC, "73456789", "CASTILLO CONDORI JUAN CARLOS", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001074
        R("9000075", 2026, 11,  9, Tramite.Revalidacion, Categoria.BIIB, "74567890", "RODRIGUEZ APAZA PAOLA ANDREA", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001075
        R("9000076", 2026, 11, 10, Tramite.Duplicado,    Categoria.BIIC, "75678901", "MORALES HUAMANI LUIS FERNANDO", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001076
        R("9000077", 2026, 11, 11, Tramite.Nueva,        Categoria.BIIC, "71234567", "RAMOS QUISPE MARIO ENRIQUE", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIC"), // Exp. 000001077
        R("9000078", 2026, 11, 12, Tramite.Nueva,        Categoria.BIIC, "72345678", "MENDOZA MAMANI ELENA SOFIA", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIC"), // Exp. 000001078
        R("9000079", 2026, 11, 13, Tramite.Nueva,        Categoria.BIIB, "73456789", "CASTILLO CONDORI JUAN CARLOS", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIB"), // Exp. 000001079
        R("9000080", 2026, 11, 14, Tramite.Duplicado,    Categoria.BIIB, "74567890", "RODRIGUEZ APAZA PAOLA ANDREA", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001080
        R("9000081", 2026, 11, 15, Tramite.Nueva,        Categoria.BIIB, "75678901", "MORALES HUAMANI LUIS FERNANDO", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIB"), // Exp. 000001081
        R("9000082", 2026, 11, 16, Tramite.Revalidacion, Categoria.BIIB, "71234567", "RAMOS QUISPE MARIO ENRIQUE", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001082
        R("9000083", 2026, 11, 17, Tramite.Duplicado,    Categoria.BIIC, "72345678", "MENDOZA MAMANI ELENA SOFIA", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001083
        R("9000084", 2026, 11, 18, Tramite.Duplicado,    Categoria.BIIB, "73456789", "CASTILLO CONDORI JUAN CARLOS", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001084
        R("9000085", 2026, 11, 19, Tramite.Nueva,        Categoria.BIIC, "74567890", "RODRIGUEZ APAZA PAOLA ANDREA", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIC"), // Exp. 000001085
        R("9000086", 2026, 11, 20, Tramite.Revalidacion, Categoria.BIIB, "75678901", "MORALES HUAMANI LUIS FERNANDO", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001086
        R("9000087", 2026, 11, 21, Tramite.Duplicado,    Categoria.BIIC, "71234567", "RAMOS QUISPE MARIO ENRIQUE", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001087
        R("9000088", 2026, 11, 22, Tramite.Revalidacion, Categoria.BIIC, "72345678", "MENDOZA MAMANI ELENA SOFIA", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001088
        R("9000089", 2026, 11, 23, Tramite.Revalidacion, Categoria.BIIB, "73456789", "CASTILLO CONDORI JUAN CARLOS", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001089
        R("9000090", 2026, 11, 24, Tramite.Duplicado,    Categoria.BIIC, "74567890", "RODRIGUEZ APAZA PAOLA ANDREA", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001090
        R("9000091", 2026, 11, 25, Tramite.Duplicado,    Categoria.BIIB, "75678901", "MORALES HUAMANI LUIS FERNANDO", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001091
        R("9000092", 2026, 11, 26, Tramite.Nueva,        Categoria.BIIB, "70112233", "QUISPE TICONA HUGO ALBERTO", "SOLICITUD DE LICENCIA NUEVA CLASE B"), // Exp. 000001092 (asunto ambiguo, se asumió B-IIB)
        R("9000093", 2026, 11, 27, Tramite.Revalidacion, Categoria.BIIB, "71223344", "FLORES CHAVEZ LUCIA MARGARITA", "SOLICITUD DE REVALIDACION DE LICENCIA CLASE B-IIB"), // Exp. 000001093
        R("9000094", 2026, 11, 28, Tramite.Duplicado,    Categoria.BIIB, "72334455", "ROJAS PACHECO DAVID ERNESTO", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001094
        R("9000095", 2026, 11, 29, Tramite.Nueva,        Categoria.BIIB, "73445566", "PAREDES LAURA MILAGROS DEL PILAR", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIB"), // Exp. 000001095
        R("9000096", 2026, 11, 30, Tramite.Revalidacion, Categoria.BIIC, "74556677", "TORRES SALAS KEVIN JAIR", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001096
        R("9000097", 2026, 12,  1, Tramite.Duplicado,    Categoria.BIIB, "75667788", "CHAVEZ ESPINOZA NANCY ROXANA", "SOLICITUD DE DUPLICADO DE LICENCIA CLASE B-IIB"), // Exp. 000001097
        R("9000098", 2026, 12,  2, Tramite.Nueva,        Categoria.BIIC, "76778899", "VILCA MEDINA PEDRO PABLO", "SOLICITUD DE LICENCIA NUEVA CATEGORIA B-IIC"), // Exp. 000001098
        R("9000099", 2026, 12,  3, Tramite.Revalidacion, Categoria.BIIB, "77889900", "HUAMANI GUTIERREZ SANDRA PATRICIA", "SOLICITUD DE REVALIDACION DE LICENCIA CATEGORIA B-IIB"), // Exp. 000001099
        R("9000100", 2026, 12,  4, Tramite.Duplicado,    Categoria.BIIC, "78990011", "CONDORI APAZA JHON EDISON", "SOLICITUD DE DUPLICADO DE LICENCIA CATEGORIA B-IIC"), // Exp. 000001100

        // ── Pagos de evaluación (cada recibo habilita 3 intentos) ─────────────────────────────────────────────
        // Asociados a expedientes de Licencia Nueva ya existentes: un recibo teórico y uno práctico por administrado.
        R("9100001", 2026, 11, 17, Tramite.EvaluacionTeorica,  Categoria.BIIB, "75678901", "MORALES HUAMANI LUIS FERNANDO", "PAGO EVALUACION TEORICA (3 INTENTOS) CATEGORIA B-IIB"), // Exp. 000001081
        R("9100002", 2026, 11, 24, Tramite.EvaluacionPractica, Categoria.BIIB, "75678901", "MORALES HUAMANI LUIS FERNANDO", "PAGO EVALUACION PRACTICA (3 INTENTOS) CATEGORIA B-IIB"), // Exp. 000001081
        R("9100003", 2026, 11, 20, Tramite.EvaluacionTeorica,  Categoria.BIIC, "74567890", "RODRIGUEZ APAZA PAOLA ANDREA", "PAGO EVALUACION TEORICA (3 INTENTOS) CATEGORIA B-IIC"), // Exp. 000001085
        R("9100004", 2026, 11, 27, Tramite.EvaluacionPractica, Categoria.BIIC, "74567890", "RODRIGUEZ APAZA PAOLA ANDREA", "PAGO EVALUACION PRACTICA (3 INTENTOS) CATEGORIA B-IIC"), // Exp. 000001085
        R("9100005", 2026, 11, 27, Tramite.EvaluacionTeorica,  Categoria.BIIB, "70112233", "QUISPE TICONA HUGO ALBERTO", "PAGO EVALUACION TEORICA (3 INTENTOS) CATEGORIA B-IIB"), // Exp. 000001092
        R("9100006", 2026, 12,  3, Tramite.EvaluacionPractica, Categoria.BIIB, "70112233", "QUISPE TICONA HUGO ALBERTO", "PAGO EVALUACION PRACTICA (3 INTENTOS) CATEGORIA B-IIB"), // Exp. 000001092
        R("9100007", 2026, 11, 30, Tramite.EvaluacionTeorica,  Categoria.BIIB, "73445566", "PAREDES LAURA MILAGROS DEL PILAR", "PAGO EVALUACION TEORICA (3 INTENTOS) CATEGORIA B-IIB"), // Exp. 000001095
        R("9100008", 2026, 12,  5, Tramite.EvaluacionPractica, Categoria.BIIB, "73445566", "PAREDES LAURA MILAGROS DEL PILAR", "PAGO EVALUACION PRACTICA (3 INTENTOS) CATEGORIA B-IIB"), // Exp. 000001095
        R("9100009", 2026, 12,  3, Tramite.EvaluacionTeorica,  Categoria.BIIC, "76778899", "VILCA MEDINA PEDRO PABLO", "PAGO EVALUACION TEORICA (3 INTENTOS) CATEGORIA B-IIC"), // Exp. 000001098
        R("9100010", 2026, 12,  9, Tramite.EvaluacionPractica, Categoria.BIIC, "76778899", "VILCA MEDINA PEDRO PABLO", "PAGO EVALUACION PRACTICA (3 INTENTOS) CATEGORIA B-IIC"), // Exp. 000001098
        R("9100011", 2026,  3, 12, Tramite.EvaluacionTeorica,  Categoria.BIIB, "71589642", "PAREDES VILCA ANA SOFIA", "PAGO EVALUACION TEORICA (3 INTENTOS) CATEGORIA B-IIB"), // Exp. 000001004
        R("9100012", 2026,  3, 19, Tramite.EvaluacionPractica, Categoria.BIIB, "71589642", "PAREDES VILCA ANA SOFIA", "PAGO EVALUACION PRACTICA (3 INTENTOS) CATEGORIA B-IIB"), // Exp. 000001004
    ];

    public Task<IReadOnlyList<Recibo>> FindAsync(int idTupa, string numeroRecibo, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<Recibo> result = Datos
            .Where(x => x.Tupa == idTupa && x.Recibo.NumeroRecibo == numeroRecibo)
            .Select(x => x.Recibo)
            .ToArray();
        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<ReciboListado>> ListAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<ReciboListado> result = Datos
            .OrderBy(x => x.Recibo.NumeroRecibo, StringComparer.Ordinal)
            .Select(x => new ReciboListado(x.Tupa, x.Nombre, x.Recibo))
            .ToArray();
        return Task.FromResult(result);
    }
}
