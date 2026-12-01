# AppRobos - Backend

API de AppRobos, una aplicación ciudadana para consultar y reportar hurtos en Medellín y el Valle de Aburrá. Recibe los reportes de los ciudadanos, calcula el riesgo y las estadísticas por zona y envía alertas a quienes tienen lugares guardados o están cerca de un hurto reciente.

## Tecnologías

- ASP.NET Core 10 (Web API) con Swagger/OpenAPI
- PostgreSQL con PostGIS (coordenadas en EPSG:4326, distancias en metros con `geography`)
- Entity Framework Core 10 con Npgsql y NetTopologySuite
- ASP.NET Core Identity con JWT
- Firebase Admin SDK para las notificaciones push
- xUnit para pruebas unitarias

## Estructura

- `BackEnd/`: proyecto de la API.
  - `Controladores/`: endpoints en `/api/...`.
  - `Reportes/`: borradores, validación y envío del reporte, ICR y mapeo de respuestas.
  - `Riesgo/`: cálculo del riesgo por reglas, textos de la recomendación y de la comparación, y sincronización de festivos.
  - `Estadisticas/`: resumen del último mes frente al anterior, horas, días, modalidades y conclusiones.
  - `Mapa/`: robos para el mapa con ETag, robos cercanos y descripciones.
  - `Alertas/`: alertas por lugar guardado y por ubicación, y envío por FCM.
  - `Ubicacion/`: ubicación actual del ciudadano para las alertas cercanas.
  - `Territorio/`: municipios, barrios, comunas y cobertura del área metropolitana.
  - `Servicios/`: procesos en segundo plano (borradores vencidos, límites de tasa).
  - `Datos/`: `DbContext` y configuración de la base.
  - `Migraciones/`: migraciones de EF Core, con SQL de PostGIS, RLS, disparadores y funciones.
- `BackEnd.Pruebas/`: pruebas unitarias del ICR, el riesgo, las estadísticas, el mapa, la vigencia de los reportes, las alertas y la autenticación.
- `Cartografia/`: GeoJSON en EPSG:4326 de los límites del área metropolitana, de los barrios de cada municipio y de las veredas de Girardota (`Cartografia/Veredas/`).

## Requisitos

- .NET SDK 10
- PostgreSQL con la extensión PostGIS (probado con PostgreSQL 18 y PostGIS 3.6)
- dotnet-ef 10.0.0:

```
dotnet tool install --global dotnet-ef --version 10.0.0
```

## Configuración

Los secretos no van en el repositorio. Se guardan con user-secrets desde la carpeta `BackEnd`:

```
dotnet user-secrets set "ConfiguracionJwt:Clave" "<mínimo 32 caracteres>"
dotnet user-secrets set "ConnectionStrings:BaseDatos" "Host=localhost;Port=5432;Database=AppRobos;Username=<rol de la API>;Password=<clave>"
dotnet user-secrets set "ConnectionStrings:BaseDatosMigraciones" "Host=localhost;Port=5432;Database=AppRobos;Username=<dueño de las tablas>;Password=<clave>"
dotnet user-secrets set "Firebase:RutaCredencial" "<ruta a la cuenta de servicio JSON>"
```

- `ConnectionStrings:BaseDatos` es la cadena que usa la API. El rol debe ser distinto del superusuario: RLS no se aplica a los superusuarios.
- `ConnectionStrings:BaseDatosMigraciones` es el dueño de las tablas. Se usa solo para migraciones y tareas de administración.
- `Firebase:RutaCredencial` es la cuenta de servicio de Firebase para enviar notificaciones. Sin ella, las alertas se guardan pero no se envían.

`appsettings.json` solo tiene la configuración sin contraseñas.

## Base de datos

1. Crear la base `AppRobos` y habilitar PostGIS.
2. Crear el rol de la API y darle permisos mínimos sobre las tablas de la aplicación. Debe ser un rol sin privilegios de superusuario.
3. Aplicar las migraciones con el dueño de las tablas:

```
cd BackEnd
dotnet ef database update --connection "<valor de ConnectionStrings:BaseDatosMigraciones>"
```

Las migraciones crean las tablas, los roles `Ciudadano` y `SuperAdmin`, los estados de cuenta, los catálogos del formulario, los municipios, los pesos del ICR y del riesgo, la configuración del sistema y las políticas de límite de tasa.

Los polígonos de barrios, comunas, veredas y del área metropolitana no vienen en las migraciones. Se cargan aparte desde los GeoJSON de `Cartografia/`.

## Ejecución

```
dotnet build BackEnd/BackEnd.csproj
dotnet run --project BackEnd
```

En desarrollo, Swagger está disponible en `/swagger`.

## Pruebas

```
dotnet test BackEnd.Pruebas/BackEnd.Pruebas.csproj
```

## Endpoints

Todos requieren el encabezado `Authorization: Bearer <token>`, salvo el registro, el login y las consultas de disponibilidad.

### Cuenta y perfil (`/api/autenticacion`)

| Ruta | Descripción |
|---|---|
| `POST /registro` | Registro de ciudadano |
| `POST /login` | Inicio de sesión |
| `GET /correo-disponible?correo=` | Indica si el correo está libre |
| `GET /telefono-disponible?telefono=` | Indica si el celular está libre (valida el formato) |
| `GET /perfil` | Perfil del usuario en sesión |
| `PUT /perfil` | Actualizar datos del perfil |
| `PUT /perfil/modo-oscuro` | Guardar la preferencia de tema |
| `PUT /perfil/contrasena` | Cambiar contraseña (cierra todas las sesiones) |

### Reportes (`/api/reportes`)

| Ruta | Descripción |
|---|---|
| `POST /` | Crear borrador |
| `GET /` | Listar los reportes visibles para el usuario |
| `GET /{id}` | Ver un reporte |
| `PUT /{id}` | Editar un borrador |
| `DELETE /{id}` | Borrar un borrador |
| `GET /{id}/revisar-envio` | Revisar qué falta antes de enviar |
| `POST /{id}/enviar` | Enviar el reporte, calcular el ICR y generar alertas |

### Catálogos y territorio

| Ruta | Descripción |
|---|---|
| `GET /api/catalogos/municipios` | Municipios |
| `GET /api/catalogos/municipios/{codigo}/barrios?busqueda=` | Barrios o sectores de un municipio |
| `GET /api/catalogos/barrios?busqueda=` | Barrios de todo el valle, con su punto para centrar el mapa |
| `GET /api/catalogos/{catalogo}` | Opciones habilitadas de una lista del formulario |
| `GET /api/territorio/cobertura` | Polígono del área metropolitana |
| `GET /api/territorio/ubicacion?latitud=&longitud=` | Municipio y barrio de un punto. Fuera del área responde 422 |

### Mapa, riesgo y estadísticas

| Ruta | Descripción |
|---|---|
| `GET /api/mapa/robos` | Robos vigentes para el mapa, con filtros por características. Usa ETag y responde 304 si no cambió |
| `GET /api/mapa/cercanos` | Robos cerca de un punto, para la sección de recientes |
| `GET /api/riesgo?latitud=&longitud=&radioMetros=&fecha=&hora=` | Riesgo de una zona para una fecha y hora (radio 500 m por defecto) |
| `GET /api/riesgo/comparar` | Comparación del riesgo de dos zonas |
| `GET /api/estadisticas/resumen` | Resumen del último mes frente al anterior, con barrios con más reportes y conclusiones |

### Alertas, lugares y ubicación

| Ruta | Descripción |
|---|---|
| `GET /api/alertas` | Alertas del ciudadano (máximo 50) |
| `GET /api/alertas/no-leidas` | Cantidad de alertas sin leer |
| `POST /api/alertas/marcar-leidas` | Marcar alertas como leídas |
| `GET /api/lugares` / `POST /api/lugares` | Lugares guardados |
| `PUT /api/lugares/{id}` / `DELETE /api/lugares/{id}` | Editar o borrar un lugar guardado |
| `POST /api/notificaciones/dispositivos` | Registrar el teléfono para notificaciones |
| `DELETE /api/notificaciones/dispositivos` | Quitar el teléfono registrado |
| `POST /api/ubicacion` | Guardar la ubicación actual (dura 2 horas) |
| `DELETE /api/ubicacion` | Dejar de compartir la ubicación |

## Reglas principales

- **Roles:** `Ciudadano` se asigna al registrarse. `SuperAdmin` se asigna en la base de datos y solo puede leer los reportes de todos los usuarios; no edita ni envía reportes ajenos.
- **Acceso a los reportes:** un ciudadano solo ve sus propios borradores. RLS en PostgreSQL aplica la restricción con el id del token. Otros usuarios reciben 404.
- **Sesión:** el token se valida contra la base en cada petición. Cambiar la contraseña o deshabilitar la cuenta cierra las sesiones abiertas.
- **Bloqueo escalonado:** tras 3 intentos fallidos se bloquea la cuenta 3 horas, luego 1 día y luego 1 semana. Desde el cuarto bloqueo, la cuenta queda deshabilitada y solo se reactiva desde la base. Un login exitoso reinicia el escalonamiento.
- **Límite de tasa:** las políticas están en la tabla `PoliticasLimiteTasa` y se recargan cada 60 segundos.
- **Reporte enviado:** no se puede modificar ni borrar. Un disparador en la base lo impide también desde fuera de la API.
- **Borradores:** vencen a los 15 días desde el primer guardado. Un proceso en segundo plano los borra cada hora.
- **Vigencia:** los robos cuentan 2 años desde su fecha de envío (hora de Bogotá). Para estadísticas del último mes, los periodos son de 30 días.
- **Mapa:** la respuesta lleva un ETag con la versión del mapa, que sube cada vez que se envía un reporte.
- **Alertas:** cada reporte enviado avisa a los ciudadanos con un lugar guardado dentro de 500 m, y a quienes tienen una ubicación compartida dentro de 500 m (excepto el autor). Cada ciudadano conserva como máximo 50 alertas.
- **Riesgo:** cálculo por reglas con 10 factores y pesos guardados en `PesosRiesgo`. Clasificación: Bajo 0–19, Medio 20–78, Alto 79–100. La víspera de un festivo cuenta como festividad.
- **Festivos:** `TrabajoFestivos` consulta `nagerholidays.com` y guarda los días en `DiasFestivos`. La API solo lee la base.
- **Cédula:** se cifra con ASP.NET Core Data Protection y nunca se devuelve. Las llaves de Data Protection deben persistirse en el despliegue.
- **Datos personales:** las ubicaciones guardan solo coordenadas y fuente; no se guarda la precisión del GPS.

## Pendientes

- Probar el envío de una notificación de Firebase con un teléfono registrado en una sesión vigente.
- Calcular municipio y barrio desde las coordenadas al guardar el reporte. Hoy la app los envía y la API los valida.
- Confirmar el radio de análisis (hoy 500 m).
- Filtros de estadísticas por comuna, barrio y tipo de hurto (RF-073).
- Estadística por sexo o género de la víctima (RF-067), cuando el dato esté disponible.
- Definir cómo se eliminan las cuentas con reportes enviados.
- Definir el despliegue.
