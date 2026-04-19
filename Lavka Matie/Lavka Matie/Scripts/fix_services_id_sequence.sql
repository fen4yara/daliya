-- Ошибка 23505 на services_pkey: sequence для id_service отстаёт от реальных id (часто после ручных INSERT/восстановления).
-- Выполнить один раз в psql или pgAdmin под своей БД:

SELECT setval(
  pg_get_serial_sequence('services', 'id_service'),
  COALESCE((SELECT MAX(id_service) FROM services), 1)
);
