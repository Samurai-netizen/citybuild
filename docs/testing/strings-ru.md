# Russian strings for owner review (`M1-07`)

Generated from `client/CityBuilder/Assets/_Project/Resources/Localization/strings-ru.json` and `content-ru.json` for the `[MANUAL]` tone and completeness read-through of `M1-07`.

- UI string keys: 454
- Content text keys: 76

## UI strings (`strings-ru.json`)

| Key | Russian |
|---|---|
| `common.close` | Закрыть |
| `common.cancel` | Отмена |
| `common.confirm` | Подтвердить |
| `common.done` | Готово |
| `common.ok` | Хорошо |
| `common.save` | Сохранить |
| `common.back` | Назад |
| `common.retry` | Повторить |
| `time.unit.h` | ч |
| `time.unit.m` | м |
| `time.unit.s` | с |
| `time.per_hour` | /ч |
| `time.just_now` | только что |
| `time.ago` | `{0}` назад |
| `error.unknown` | Что-то пошло не так. Попробуйте снова |
| `error.rate_limited_wait` | Слишком много запросов. Подождите `{0}` с |
| `error.authentication_required` | Сессия истекла. Попробуйте через мгновение |
| `error.invalid_argument` | Запрос оказался неверным |
| `error.unknown_building_type` | Такой постройки не существует |
| `error.building_locked` | Сначала нужно исследование |
| `error.out_of_bounds` | Это место за пределами города |
| `error.tile_occupied` | Эта клетка уже занята |
| `error.insufficient_resource` | Не хватает припасов |
| `error.insufficient_workers` | Не хватает свободных рук. Постройте избы |
| `error.worker_limit` | Здесь больше нельзя назначить работников |
| `error.no_free_builder` | Все плотники заняты |
| `error.building_not_found` | Этой постройки больше нет |
| `error.building_busy` | Постройка ещё строится или улучшается |
| `error.max_level` | Уже высший уровень |
| `error.unknown_research` | Такого исследования не существует |
| `error.research_locked` | Сначала завершите прежнее исследование |
| `error.research_in_progress` | Другое исследование уже идёт |
| `error.research_completed` | Уже исследовано |
| `error.road_not_found` | Здесь больше нет дороги |
| `error.building_limit` | В городе уже предел таких построек |
| `error.no_science_building` | Сначала постройте Скрипторий |
| `error.unknown_item` | Такого товара не существует |
| `error.amount_mode_locked` | Для этой меры нужно исследование |
| `error.item_not_accepted` | Эта постройка не принимает такой товар |
| `error.nothing_to_carry` | Нечего нести |
| `error.invalid_route` | Маршрут не годится. Проверьте остановки |
| `error.no_free_courier` | Все гонцы заняты. Добавьте гонца или снимите маршрут |
| `error.delivery_queue_full` | Очередь гонца полна. Отмените часть поручений |
| `error.routes_locked` | Для постоянных маршрутов нужен Скрипторий |
| `error.courier_busy` | Гонец занят: у него есть поручения или груз |
| `error.delivery_not_found` | Эта доставка уже завершена |
| `error.terrain_blocked` | На воде, в лесу и на скалах строить нельзя |
| `error.land_closed` | Эта земля ещё не отмежёвана. Откройте исследованием |
| `error.needs_forest` | Хижине лесоруба нужен лес рядом |
| `error.needs_rock` | Каменоломне нужны скалы рядом |
| `error.needs_fertile_soil` | Хутору нужна пашня |
| `error.bridge_locked` | Для моста нужно «Мостовое дело» |
| `error.no_path` | Между постройками нет пути. Проложите дорогу или мост |
| `error.unknown_goal` | Этой задачи нет в Летописи |
| `error.goal_not_completed` | Сначала выполните задачу |
| `error.goal_already_claimed` | Эта награда уже получена |
| `error.order_not_found` | Этого заказа больше нет. Загляните на доску |
| `error.order_goods_short` | В Торжке ещё не хватает нужных товаров |
| `error.order_building_paused` | Возобновите работу Торжка для торговли |
| `error.order_building_missing` | Торговать может только достроенный Торжок |
| `error.not_demolishable` | Эту постройку нельзя снести |
| `error.goods_inside` | Внутри есть товары. Подтвердите, чтобы потерять их |
| `error.unknown_decoration` | Такого украшения не существует |
| `error.decoration_not_owned` | Таких украшений больше не осталось |
| `error.decoration_not_found` | Здесь нет украшения |
| `error.research_not_running` | Это исследование уже не идёт |
| `error.idempotency_conflict` | Эта команда уже выполнена. Попробуйте снова |
| `error.rate_limited` | Слишком много запросов. Подождите немного |
| `error.concurrency_conflict` | Город был занят. Попробуйте снова |
| `error.internal_error` | Ошибка на сервере. Попробуйте позже |
| `error.version_mismatch` | Версия игры устарела. Обновите игру |
| `error.client_network` | Нет связи. Проверьте сеть и попробуйте снова |
| `error.client_timeout` | Сервер не ответил вовремя. Попробуйте снова |
| `error.client_invalid_response` | Ответ сервера не распознан. Попробуйте позже |
| `error.command_failed` | Не удалось выполнить. Попробуйте снова |
| `success.place_building` | Стройка началась |
| `success.upgrade_building` | Улучшение началось |
| `success.assign_workers` | Работники назначены |
| `success.start_research` | Исследование началось |
| `success.start_trip` | Гонец отправлен |
| `success.place_roads` | Дорога проложена |
| `success.upgrade_roads` | Дорога улучшена |
| `success.remove_roads` | Дорога снята |
| `success.set_route` | Маршрут сохранён |
| `success.reenergize_couriers` | Гонцы перевели дух |
| `success.cancel_delivery` | Доставка отменена |
| `success.set_paused` | Пауза изменена |
| `success.claim_goal_reward` | Награда получена |
| `success.fulfil_order` | Заказ выполнен |
| `success.dismiss_order` | Купец отпущен |
| `success.rename_city` | Город переименован |
| `success.move_building` | Постройка перенесена |
| `success.demolish_building` | Постройка снесена |
| `success.place_decoration` | Украшение поставлено |
| `success.put_away_decoration` | Украшение убрано |
| `success.cancel_research` | Исследование отменено |
| `build.title` | Строить |
| `build.hint` | Выберите постройку, затем свободную клетку |
| `build.decorations_button` | Украшения |
| `build.roads_button` | Дороги |
| `build.free` | Бесплатно |
| `town.rename_button` | Назвать город |
| `chronicle.claim` | Забрать |
| `inspector.pause` | Пауза |
| `inspector.send_delivery` | Отправить гонца |
| `inspector.order_board` | Доска заказов |
| `inspector.couriers_heading` | Гонцы |
| `inspector.edit_routes` | Маршруты |
| `inspector.upgrade` | Улучшить |
| `inspector.move` | Перенести |
| `inspector.demolish` | Снести |
| `courier.reenergize` | Подбодрить гонцов |
| `courier.resting_title` | Гонцы отдыхают |
| `courier.not_now` | Не сейчас |
| `orders.title` | Заказы |
| `orders.fulfil` | Выполнить |
| `orders.dismiss` | Отказать |
| `placement.place` | Поставить |
| `research.title` | Исследования |
| `research.cancel` | Отменить исследование |
| `research.fund` | Изучить |
| `roads.remove` | Снять дорогу |
| `roads.upgrade` | Улучшить дорогу |
| `roads.build` | Проложить дорогу |
| `routes.action.take` | Взять |
| `routes.next_courier` | След. гонец |
| `routes.revert` | Сбросить |
| `routes.save` | Сохранить маршрут |
| `routes.up` | Выше |
| `routes.down` | Ниже |
| `routes.add_action` | + Действие |
| `amount.all` | Всё |
| `amount.half` | Половину |
| `amount.quarter` | Четверть |
| `trip.send` | Отправить |
| `welcome.back_to_town` | Вернуться в город |
| `conn.avail.connecting` | Подключение… |
| `conn.avail.offline` | Нет связи |
| `conn.avail.server_error` | Ошибка на сервере |
| `conn.avail.unauthorized` | Выход из учётной записи |
| `conn.avail.incompatible` | Нужно обновление |
| `conn.banner.offline` | Нет связи. Город на экране может быть не обновлён. |
| `conn.banner.server_error` | Ошибка на сервере. Город на экране может быть не обновлён. |
| `conn.banner.unauthorized` | Выход из учётной записи. Сервер не принял вход. |
| `conn.banner.blocking_title` | Нужно обновление |
| `conn.banner.blocking_message` | Версия игры не подходит к серверу. Установите свежую версию и откройте игру снова. |
| `conn.banner.sign_in_again` | Войти снова |
| `conn.banner.check_again` | Проверить снова |
| `conn.banner.trying` | Пробуем… |
| `conn.banner.last_synced` | Обновлено `{0}` |
| `conn.status.initial` | Нет подключения |
| `conn.status.connecting` | Подключение... |
| `conn.status.cannot_start` | Не удалось запустить |
| `conn.status.bad_settings` | Неверные настройки подключения: `{0}` |
| `conn.status.invalid_content` | Данные игры с сервера повреждены |
| `conn.status.reason_timeout` | сервер не ответил вовремя |
| `conn.status.reason_unreachable` | не удаётся связаться с сервером |
| `conn.status.offline` | Нет связи: `{0}``{1}` |
| `conn.status.unauthorized` | Выход: сервер не принял вход`{0}` |
| `conn.status.other_content_version` |  (другая версия данных) |
| `conn.status.incompatible` | Нужно обновление: игра не совпадает с сервером`{0}` |
| `conn.status.server_problem` | Ошибка сервера: сервер недоступен`{0}` |
| `conn.status.era_fallback` | Эпоха `{0}` |
| `conn.status.connected` | Подключено - `{0}` - `{1}`: `{2}` |
| `conn.status.fail_network` | Не удаётся связаться с сервером |
| `conn.status.fail_timeout` | Сервер не ответил вовремя |
| `conn.status.fail_invalid_response` | Ответ сервера не распознан |
| `conn.status.fail_no_dev_login` | На сервере отключён вход разработчика |
| `conn.status.fail_bad_dev_name` | Сервер отклонил имя игрока |
| `conn.status.fail_rate_limited` | Слишком много запросов, попробуйте позже |
| `conn.status.fail_generic` | Сервер недоступен |
| `conn.status.not_connected` | Нет подключения: `{0}` (`{1}`) |
| `conn.status.more_errors` | ... и ещё `{0}` |
| `town.name.unavailable` | Город пока нельзя переименовать |
| `town.name.too_short` | Не короче `{0}` символов |
| `town.name.too_long` | Не длиннее `{0}` символов |
| `town.name.invalid_char` | Только буквы, цифры, одиночные пробелы, - и ' |
| `town.name.denied` | Такое название не подходит |
| `welcome.nothing_happened` | За время отсутствия ничего не произведено и не завершено. |
| `welcome.heading.produced` | Произведено |
| `welcome.heading.used` | Потрачено |
| `welcome.heading.moved` | Перенесено |
| `welcome.heading.delivered` | Доставлено |
| `welcome.heading.couriers` | Гонцы |
| `welcome.heading.buildings` | Постройки |
| `welcome.heading.research` | Исследования |
| `welcome.heading.chronicle` | Летопись |
| `welcome.title` | Пока вас не было (`{0}`) |
| `welcome.couriers_worked` | В работе `{0}` |
| `welcome.station_fallback` | двор `{0}` |
| `welcome.courier_tired` | Гонец `{0}` (`{1}`) устал спустя `{2}` |
| `welcome.building_built` | `{0}`: построено |
| `welcome.building_upgraded` | `{0}`: уровень `{1}` |
| `welcome.reward_ready_suffix` |  — награда ждёт |
| `build.cost` | Цена: `{0}` |
| `build.time` | Стройка: `{0}` |
| `build.max_workers` | Работников до: `{0}` |
| `build.requires` | Нужно: `{0}` |
| `build.requires_research_fallback` | исследование |
| `build.hint.queued` | Плотники заняты: встанет в очередь |
| `build.hint.not_enough` | Не хватает: `{0}` |
| `build.provides_workers.one` | Даёт `{0}` работника |
| `build.provides_workers.few` | Даёт `{0}` работников |
| `build.provides_workers.many` | Даёт `{0}` работников |
| `build.recipe_nothing` | Ничего |
| `build.recipe_line.one` | `{1}` → `{2}` · `{3}` при `{0}` работнике |
| `build.recipe_line.few` | `{1}` → `{2}` · `{3}` при `{0}` работниках |
| `build.recipe_line.many` | `{1}` → `{2}` · `{3}` при `{0}` работниках |
| `deco.none` | Украшений пока нет: их дают задачи Летописи и обоз. |
| `deco.to_place` | `{0}` в запасе |
| `deco.all_placed` | Все стоят |
| `deco.count_line` | `{0}` · стоит `{1}` |
| `placement.pick_tile` | `{0}`: выберите клетку для постройки |
| `placement.confirm` | Построить «`{0}`» на `{1}`? |
| `placement.sending` | Строим «`{0}`» на `{1}`… |
| `placement.move_pick` | Перенести «`{0}`»: выберите клетку |
| `placement.move_confirm` | Перенести «`{0}`» на `{1}`? |
| `placement.move_sending` | Переносим «`{0}`»… |
| `placement.deco_pick` | `{0}`: выберите клетку |
| `placement.deco_confirm` | Поставить «`{0}`» на `{1}`? |
| `placement.deco_sending` | Ставим «`{0}`» на `{1}`… |
| `placement.tile_occupied` | Эта клетка занята |
| `hud.builders_queued` | `{0}` · в очереди `{1}` |
| `hud.couriers_resting.one` | `{0}` гонец отдыхает |
| `hud.couriers_resting.few` | `{0}` гонца отдыхают |
| `hud.couriers_resting.many` | `{0}` гонцов отдыхают |
| `hud.conn.connecting` | Подключение |
| `hud.conn.online` | В сети |
| `hud.conn.offline` | Нет связи |
| `hud.conn.unauthorized` | Выход |
| `hud.conn.incompatible` | Нужно обновление |
| `hud.conn.server_error` | Ошибка сервера |
| `hud.research.idle` | Нет исследования |
| `hud.research.waiting` | Ждёт товары |
| `roads.reason.occupied` | Клетка занята |
| `roads.reason.out_of_bounds` | За пределами города |
| `roads.reason.terrain_blocked` | В лесу и на скалах дороги не кладут |
| `roads.reason.land_closed` | Земля не отмежёвана |
| `roads.reason.no_road` | На клетке нет дороги |
| `roads.reason.max_level` | Уже высший уровень |
| `roads.reason.at_tile` | `{0}` (`{1}`) |
| `roads.reason.not_enough_coins` | Не хватает монет |
| `roads.pick_prompt` | `{0}`: нажмите или проведите по клеткам |
| `roads.cost_per_tile` | Цена: `{0}` `{1}` / кл. · `{2}` |
| `roads.tiles.one` | `{0}` клетка |
| `roads.tiles.few` | `{0}` клетки |
| `roads.tiles.many` | `{0}` клеток |
| `roads.building` | Прокладываем «`{0}`» (`{1}`)… |
| `roads.confirm_build` | Проложить «`{0}`» (`{1}`)? |
| `roads.cost_total` | Цена: `{0}` `{1}` |
| `roads.cost_total_speed` | Цена: `{0}` `{1}` · `{2}` |
| `roads.at_single` | на `{0}` |
| `roads.level_prompt` | `{0}` · Уровень `{1}` `{2}` |
| `roads.upgrade_detail` | `{0}` → Улучшить до «`{1}`» (`{2}`): `{3}` `{4}` |
| `roads.highest_detail` | `{0}` · Высший уровень дороги |
| `roads.speed_per_tile` | `{0}``{1}` / кл. |
| `trip.reason.target_rejects` | Цель не принимает и не хранит этот товар |
| `trip.reason.no_workers` | Нет свободных работников |
| `trip.reason.no_courier` | Нет свободного гонца: все на маршрутах |
| `trip.reason.queue_full` | Очередь этого гонца заполнена |
| `trip.reason.nothing` | Нечего нести |
| `trip.pick_target` | Отправить из «`{0}`» — выберите цель |
| `trip.sending` | Отправляем `{0}` `{1}` в «`{2}`»… |
| `trip.confirm` | Отправить `{0}` `{1}` в «`{2}`» |
| `trip.walk_time` | путь `{0}` |
| `trip.carrier_worker` | работник |
| `trip.carrier_courier` | Гонец `{0}` (`{1}`) |
| `trip.resting_suffix` |  (отдыхает) |
| `trip.loads.one` | `{0}` рейс |
| `trip.loads.few` | `{0}` рейса по `{1}` |
| `trip.loads.many` | `{0}` рейсов по `{1}` |
| `research.effect.unlocks` | Открывает «`{0}`» |
| `research.effect.labor` | `{0}`: −`{1}` труда |
| `research.effect.storage` | +`{0}` к складу (`{1}`) |
| `research.effect.walk_speed` | +`{0}` к скорости хода |
| `research.effect.unlock_percent` | Открывает доли в процентах |
| `research.effect.unlock_exact` | Открывает точные числа |
| `research.effect.max_level` | `{0}`: +`{1}` к макс. уровню |
| `research.effect.builder.one` | +`{0}` плотник |
| `research.effect.builder.few` | +`{0}` плотника |
| `research.effect.builder.many` | +`{0}` плотников |
| `research.effect.charter` | Дарует Вольную грамоту |
| `research.effect.open_land` | Открывает новые земли |
| `research.effect.bridges_fallback` | мосты |
| `research.starting` | Начинаем исследование… |
| `research.busy` | Идёт другое исследование |
| `research.takes` | Займёт `{0}` |
| `research.status.done` | Изучено |
| `research.status.waiting` | Ждёт товары: `{0}` |
| `research.status.in_progress` | Изучается · осталось `{0}` |
| `research.status.ready` | Можно изучать |
| `research.science_fallback` | Скрипторий |
| `research.rule` | Изучите всё, чтобы перейти в новую эпоху |
| `research.header` | `{0}` — `{1}` / `{2}` изучено |
| `inspector.level_of` | Уровень `{0}` из `{1}` |
| `inspector.resume` | Продолжить |
| `inspector.pausing` | Ставим на паузу… |
| `inspector.resuming` | Возобновляем… |
| `inspector.couriers_home_in` | Гонцы вернутся через `{0}` |
| `inspector.couriers_all_home` | Все гонцы на месте |
| `inspector.stops_after_batch` | Остановится после этой партии |
| `inspector.preview_couriers.one` | С `{0}` гонцом |
| `inspector.preview_couriers.few` | С `{0}` гонцами |
| `inspector.preview_couriers.many` | С `{0}` гонцами |
| `inspector.preview_workers.one` | При `{0}` работнике: `{1}` |
| `inspector.preview_workers.few` | При `{0}` работниках: `{1}` |
| `inspector.preview_workers.many` | При `{0}` работниках: `{1}` |
| `inspector.updating_workers` | Назначаем работников… |
| `inspector.max_workers_at_level` | На этом уровне не более `{0}` работников |
| `inspector.highest_level` | Высший уровень |
| `inspector.upgrade_requested` | Улучшение запрошено… |
| `inspector.upgrade_to` | Улучшить до уровня `{0}` |
| `inspector.gain_workers` | Работников: `{0}` → `{1}` |
| `inspector.gain_couriers` | Гонцов `{0}` → `{1}` · Ноша `{2}` → `{3}` |
| `inspector.gain_storage` | Склад: `{0}` |
| `inspector.gain_housing` | Даёт работников: `{0}` → `{1}` |
| `inspector.upgrade_queued` | Улучшение в очереди (`{0}`) |
| `inspector.busy_job` | Занято, пока не завершена текущая работа |
| `inspector.status.constructing` | Строится |
| `inspector.status.upgrading` | Улучшается до уровня `{0}` |
| `inspector.status.queued` | В очереди (`{0}`) |
| `inspector.status.producing` | Работает |
| `inspector.status.ready` | Готово |
| `inspector.status.no_workers` | Нет работников |
| `inspector.status.waiting_input` | Ждёт: `{0}` |
| `inspector.status.storage_full` | Склад полон: `{0}` |
| `inspector.status.paused` | На паузе |
| `inspector.time.ready_in` | Готово через `{0}` |
| `inspector.time.upgrade_in` | Улучшение через `{0}` |
| `inspector.time.next_batch_in` | Следующая партия через `{0}` |
| `inspector.rates.makes` | Даёт `{0}` |
| `inspector.rates.uses_and_makes` | Тратит `{0}` · `{1}` |
| `inspector.still_needs` | Ещё нужно: `{0}` |
| `inspector.trip.stuck_to` | Доставка в «`{0}`» застряла: нет пути |
| `inspector.trip.stuck_from` | Доставка из «`{0}`» застряла: нет пути |
| `inspector.trip.waiting_put_back` | Ждёт, чтобы вернуть `{0}`: нет места |
| `inspector.trip.bringing_back` | Возвращает `{0}` из «`{1}`» · `{2}` |
| `inspector.trip.sending` | Несёт `{0}` в «`{1}`» · `{2}` |
| `inspector.trip.incoming` | Идёт `{0}` из «`{1}`» · `{2}` |
| `inspector.no_couriers` | Гонцов пока нет: назначьте работников на двор |
| `inspector.route_prefix` | Маршрут: `{0}` |
| `inspector.no_route` | Нет маршрута |
| `inspector.courier_line` | Гонец `{0}` · `{1}` · Силы `{2}` из `{3}` · `{4}` |
| `inspector.queue_route_title` | Гонец `{0}` · Маршрут: `{1}` |
| `inspector.queue_deliveries_title` | Гонец `{0}` · `{1}` |
| `inspector.queue_now_suffix` |  · в пути |
| `inspector.deliveries.one` | `{0}` доставка |
| `inspector.deliveries.few` | `{0}` доставки |
| `inspector.deliveries.many` | `{0}` доставок |
| `inspector.routes_locked_fallback` | другая постройка |
| `inspector.routes_locked_note` | Для постоянных маршрутов нужен «`{0}`». Пока гонцы носят разовые заказы |
| `inspector.courier_state.walking` | В пути |
| `inspector.courier_state.returning` | Возвращается |
| `inspector.courier_state.resting` | Отдыхает |
| `inspector.courier_state.blocked` | Застрял: нет пути |
| `inspector.courier_state.idle` | На дворе |
| `inspector.building_fallback` | Постройка #`{0}` |
| `routes.reason.two_stops` | В маршруте нужно не меньше 2 остановок |
| `routes.reason.last_is_first` | Последняя остановка совпадает с первой: уберите или сдвиньте одну |
| `routes.reason.missing_building` | Постройка на остановке исчезла: уберите эту остановку |
| `routes.reason.courier_busy` | У этого гонца ещё есть доставки: сначала отмените их |
| `routes.reason.no_changes` | Изменений нет |
| `routes.refuse.unfinished` | Остановкой может быть только достроенное здание |
| `routes.refuse.max_stops` | В маршруте не более `{0}` остановок |
| `routes.refuse.repeat_self` | Остановка не может идти дважды подряд |
| `routes.refuse.repeat_neighbour` | Остановка не может стоять рядом с тем же зданием |
| `routes.refuse.max_actions` | На остановке не более `{0}` действий |
| `routes.refuse.min_action` | На остановке нужно хотя бы одно действие: уберите остановку |
| `routes.note.percent` | Для процентов нужно: `{0}` |
| `routes.note.exact` | Для точных чисел нужно: `{0}` |
| `routes.next_stop_in` | До следующей через `{0}` |
| `routes.action.put` | Сложить |
| `routes.missing_building` | Постройка исчезла |
| `routes.clear` | Очистить маршрут |
| `routes.empty_summary` | Нет маршрута: нажмите на постройки на карте, чтобы добавить остановки |
| `routes.stops.one` | `{0}` остановка |
| `routes.stops.few` | `{0}` остановки |
| `routes.stops.many` | `{0}` остановок |
| `routes.lap_suffix` |  · круг `{0}` |
| `routes.locked_fallback` | нужную постройку |
| `routes.locked_reason` | Для постоянных маршрутов сначала постройте «`{0}`» |
| `goal.town_named` | Назовите город |
| `goal.produced` | Произведите `{0}` (`{1}`) |
| `goal.research_done` | Изучите «`{0}`» |
| `goal.bridge.one` | Постройте мост |
| `goal.bridge.few` | Постройте `{0}` пролёта моста |
| `goal.bridge.many` | Постройте `{0}` пролётов моста |
| `goal.road.one` | Проложите 1 клетку дороги |
| `goal.road.few` | Проложите `{0}` клетки дороги |
| `goal.road.many` | Проложите `{0}` клеток дороги |
| `goal.route.one` | Настройте маршрут гонца |
| `goal.route.few` | Настройте `{0}` маршрута гонцов |
| `goal.route.many` | Настройте `{0}` маршрутов гонцов |
| `goal.order.one` | Выполните заказ купца |
| `goal.order.few` | Выполните `{0}` заказа купцов |
| `goal.order.many` | Выполните `{0}` заказов купцов |
| `goal.caravan.one` | Снарядите обоз |
| `goal.caravan.few` | Снарядите `{0}` обоза |
| `goal.caravan.many` | Снарядите `{0}` обозов |
| `goal.every_type_at_level` | Все виды построек — уровень `{0}` |
| `goal.any_building_level.one` | Любая постройка уровня `{1}` |
| `goal.any_building_level.few` | `{0}` постройки уровня `{1}` |
| `goal.any_building_level.many` | `{0}` построек уровня `{1}` |
| `goal.building_level_one` | `{0}` — уровень `{1}` |
| `goal.building_level_many` | `{0}` × `{1}` — уровень `{2}` |
| `goal.build_one_a` | Постройте «`{0}`» |
| `goal.build_one_an` | Постройте «`{0}`» |
| `goal.build_many` | Постройте `{0}` × «`{1}`» |
| `chronicle.title` | Летопись |
| `chronicle.ready` | Можно забрать |
| `chronicle.claimed` | Получено |
| `chronicle.claiming` | Забираем… |
| `chronicle.complete` | Завершена |
| `chronicle.locked` | Закрыта |
| `chronicle.chapter_title` | Глава `{0}` · `{1}` |
| `chronicle.chapter_done` | `{0}` / `{1}` готово |
| `orders.screen_title` | Заказы купцов |
| `orders.closed_board` | Достройте Торжок, чтобы принимать заказы купцов |
| `orders.refill_due` | Новый заказ уже в пути |
| `orders.caravan_due` | Обоз уже на подходе |
| `orders.fulfilling` | Выполняем… |
| `orders.sending_away` | Отпускаем… |
| `orders.next_caravan_in` | Следующий обоз через `{0}` |
| `orders.new_order_in` | Новый заказ через `{0}` |
| `demolish.title_fallback` | Снести? |
| `demolish.title` | Снести «`{0}`»? |
| `demolish.refund` | Вернётся `{0}` `{1}` |
| `demolish.loss` | Пропадёт при сносе: `{0}` |
| `research.cancel_title` | Отменить «`{0}`»? |
| `research.cancel_refund` | Вернётся `{0}` `{1}`. Доставленные товары не вернутся. |
| `courier.reenergize_message` | Чтобы сделать это, нужно подбодрить гонцов |
| `build.buildings_button` | Постройки |
| `inspector.cancel_all` | Отменить всё |
| `settings.title` | Настройки |
| `settings.language` | Язык |
| `settings.language_ru` | Русский |
| `settings.language_en` | English |
| `settings.audio` | Звук |
| `settings.music` | Музыка |
| `settings.sound` | Звуки |
| `settings.percent` | `{0}` % |
| `settings.notifications` | Уведомления |
| `settings.notify_orders` | Заказы и обоз |
| `settings.notify_research` | Завершение исследований |
| `settings.notify_construction` | Завершение построек |
| `settings.on` | Вкл |
| `settings.off` | Выкл |
| `settings.links` | Сведения |
| `settings.privacy_policy` | Политика конфиденциальности |
| `settings.support` | Поддержка |
| `settings.about` | Об игре |
| `settings.player_id` | Игрок: `{0}` |
| `settings.app_version` | Версия приложения: `{0}` |
| `settings.content_version` | Версия данных: `{0}` |

## Content names (`content-ru.json`)

### `item`

| Key | Russian |
|---|---|
| `item.coins` | монеты |
| `item.logs` | брёвна |
| `item.planks` | доски |
| `item.stone` | камень |
| `item.cut_stone` | тёсаный камень |
| `item.grain` | зерно |
| `item.flour` | мука |
| `item.bread` | хлеб |

### `building`

| Key | Russian |
|---|---|
| `building.house` | Изба |
| `building.woodcutter` | Хижина лесоруба |
| `building.sawmill` | Лесопилка |
| `building.quarry` | Каменоломня |
| `building.stonemason` | Двор каменотёса |
| `building.farm` | Хутор |
| `building.windmill` | Ветряная мельница |
| `building.bakery` | Пекарня |
| `building.trading_post` | Торжок |
| `building.scriptorium` | Скрипторий |
| `building.courier_station` | Ямской двор |
| `building.warehouse` | Амбар |
| `building.town_hall` | Ратуша |

### `research`

| Key | Russian |
|---|---|
| `research.trade_charter` | Торговая грамота |
| `research.honest_scales` | Честные весы |
| `research.town_charter` | Вольная грамота |
| `research.sharp_axes` | Острые топоры |
| `research.frame_saw` | Рамная пила |
| `research.stone_cutting` | Камнетёсное дело |
| `research.open_fields` | Распашка полей |
| `research.milling` | Мельничное дело |
| `research.storehouses` | Закрома |
| `research.timber_framing` | Плотницкое дело |
| `research.masonry` | Каменное зодчество |
| `research.guild_of_masons` | Артель каменщиков |
| `research.tally_sticks` | Бирки |
| `research.sturdy_boots` | Крепкие сапоги |
| `research.bridge_building` | Мостовое дело |
| `research.land_survey` | Межевание |

### `decoration`

| Key | Russian |
|---|---|
| `decoration.well` | Колодец |
| `decoration.signpost` | Указатель |
| `decoration.banner` | Знамя |
| `decoration.market_cross` | Рыночный столб |
| `decoration.flower_bed` | Клумба |
| `decoration.bench` | Скамья |
| `decoration.hay_cart` | Воз сена |
| `decoration.fountain` | Фонтан |
| `decoration.duke_statue` | Памятник князю |

### `chapter`

| Key | Russian |
|---|---|
| `chapter.1` | Переправа |
| `chapter.2` | Дороги и гонцы |
| `chapter.3` | Камень и река |
| `chapter.4` | Хлеб для города |
| `chapter.5` | Вольная грамота |
| `chapter.6` | Вольный город |

### `merchant`

| Key | Russian |
|---|---|
| `merchant.woodmonger` | Пров-лесоторговец |
| `merchant.stone_dealer` | купец Ермолай |
| `merchant.miller_buyer` | мельничиха Дуня |
| `merchant.baker_buyer` | трактирщица Матрёна |
| `merchant.quartermaster` | княжий ключник Савва |
| `merchant.river_trader` | Садко, речной купец |

### `road`

| Key | Russian |
|---|---|
| `road.1` | Тропа |
| `road.2` | Гать |
| `road.bridge` | Мост |

### `terrain`

| Key | Russian |
|---|---|
| `terrain.grass` | луг |
| `terrain.forest` | лес |
| `terrain.rock` | скалы |
| `terrain.fertilesoil` | пашня |
| `terrain.water` | вода |

### `branch`

| Key | Russian |
|---|---|
| `branch.trade` | Торговля |
| `branch.production` | Ремёсла |
| `branch.construction` | Зодчество |
| `branch.logistics` | Пути |

### `advisor`

| Key | Russian |
|---|---|
| `advisor.builder` | мастер Гордей |
| `advisor.merchant` | Агафья |
| `advisor.scribe` | брат Пимен |
| `advisor.courier` | Фрол |

### `era`

| Key | Russian |
|---|---|
| `era.1` | Раннее Средневековье |

### `town`

| Key | Russian |
|---|---|
| `town.default_name` | Новый Брод |
