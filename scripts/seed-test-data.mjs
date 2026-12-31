import { spawnSync } from 'node:child_process'
import http from 'node:http'
import path from 'node:path'
import { fileURLToPath } from 'node:url'

const scriptDirectory = path.dirname(fileURLToPath(import.meta.url))
const repositoryDirectory = path.resolve(scriptDirectory, '..')
const skipReset = process.argv.includes('--no-reset')
const validateOnly = process.argv.includes('--validate-only')
const seedArgument = process.argv.find((argument) => argument.startsWith('--seed='))
const seed = seedArgument
  ? Number.parseInt(seedArgument.slice('--seed='.length), 10) >>> 0
  : (Date.now() ^ Math.floor(Math.random() * 0xffffffff)) >>> 0
const targetYear = 2027
const targetMonths = [10, 11, 12]
const characteristicEffectiveDate = `${targetYear - 1}-10-01`

const articleRoots = [
  {
    name: 'Доходы медицинских услуг',
    typeId: 1,
    groups: [
      {
        name: 'Амбулаторный приём',
        items: [
          'Первичная консультация терапевта',
          'Повторная консультация терапевта',
          'Консультация кардиолога',
          'Консультация невролога',
          'Консультация эндокринолога',
        ],
      },
      {
        name: 'Специализированная помощь',
        items: [
          'Консультация хирурга',
          'Консультация травматолога-ортопеда',
          'Консультация гинеколога',
          'Консультация офтальмолога',
          'Консультация оториноларинголога',
        ],
      },
    ],
  },
  {
    name: 'Доходы диагностических исследований',
    typeId: 1,
    groups: [
      {
        name: 'Лабораторные исследования',
        items: [
          'Общий анализ крови',
          'Биохимический анализ крови',
          'Общий анализ мочи',
          'Гормональные исследования',
          'Микробиологические исследования',
        ],
      },
      {
        name: 'Инструментальная диагностика',
        items: [
          'Ультразвуковое исследование',
          'Рентгенография',
          'Компьютерная томография',
          'Магнитно-резонансная томография',
          'Эндоскопические исследования',
        ],
      },
    ],
  },
  {
    name: 'Доходы стационарной помощи',
    typeId: 1,
    groups: [
      {
        name: 'Плановое лечение',
        items: [
          'Плановое терапевтическое лечение',
          'Плановое хирургическое лечение',
          'Дневной стационар',
          'Реабилитационное лечение',
          'Медицинское наблюдение в стационаре',
        ],
      },
      {
        name: 'Экстренная и интенсивная помощь',
        items: [
          'Экстренная госпитализация',
          'Неотложная медицинская помощь',
          'Интенсивная терапия',
          'Анестезиологическое пособие',
          'Палата наблюдения и лечения',
        ],
      },
    ],
  },
  {
    name: 'Программы и сопутствующие доходы',
    typeId: 1,
    groups: [
      {
        name: 'Программы обслуживания',
        items: [
          'Диспансеризация взрослого населения',
          'Профилактический медицинский осмотр',
          'Вакцинация',
          'Программа управления хроническими заболеваниями',
          'Комплексная программа реабилитации',
        ],
      },
      {
        name: 'Прочие медицинские и сервисные доходы',
        items: [
          'Обучение пациентов',
          'Проведение медицинских осмотров',
          'Аренда медицинских кабинетов',
          'Продажа медицинских изделий',
          'Прочие медицинские услуги',
        ],
      },
    ],
  },
  {
    name: 'Оплата труда',
    typeId: 2,
    groups: [
      {
        name: 'Оплата медицинского персонала',
        items: [
          'Заработная плата врачей',
          'Заработная плата среднего медицинского персонала',
          'Заработная плата младшего медицинского персонала',
          'Ночные и праздничные доплаты',
          'Вознаграждение совместителей',
        ],
      },
      {
        name: 'Оплата административного и вспомогательного персонала',
        items: [
          'Заработная плата административного персонала',
          'Заработная плата хозяйственного персонала',
          'Заработная плата сотрудников информационных технологий',
          'Премиальные выплаты персоналу',
          'Страховые взносы фонда оплаты труда',
        ],
      },
    ],
  },
  {
    name: 'Лекарства и медицинские материалы',
    typeId: 2,
    groups: [
      {
        name: 'Лекарственные препараты',
        items: [
          'Лекарства для стационара',
          'Лекарства для экстренной помощи',
          'Лекарственные средства для поликлиники',
          'Вакцины и иммунобиологические препараты',
          'Инфузионные растворы',
        ],
      },
      {
        name: 'Медицинские изделия и расходные материалы',
        items: [
          'Шприцы и инфузионные системы',
          'Перевязочные материалы',
          'Реагенты для лаборатории',
          'Хирургические расходные материалы',
          'Стерильные расходные материалы',
        ],
      },
    ],
  },
  {
    name: 'Медицинское оборудование и информационные технологии',
    typeId: 2,
    groups: [
      {
        name: 'Медицинская техника',
        items: [
          'Закупка медицинской техники',
          'Ремонт медицинского оборудования',
          'Техническое обслуживание медтехники',
          'Поверка измерительных приборов',
          'Запасные части для медицинского оборудования',
        ],
      },
      {
        name: 'Информационные технологии',
        items: [
          'Программное обеспечение и лицензии',
          'Обслуживание информационных систем',
          'Компьютерная техника и периферия',
          'Каналы связи и интернет',
          'Защита информации и резервное копирование',
        ],
      },
    ],
  },
  {
    name: 'Здания, коммунальные услуги и транспорт',
    typeId: 2,
    groups: [
      {
        name: 'Содержание зданий',
        items: [
          'Электроэнергия',
          'Теплоснабжение',
          'Водоснабжение и водоотведение',
          'Уборка помещений',
          'Текущий ремонт зданий',
        ],
      },
      {
        name: 'Эксплуатация и транспорт',
        items: [
          'Вывоз медицинских отходов',
          'Охрана и пожарная безопасность',
          'Обслуживание лифтов и инженерных сетей',
          'Транспортные расходы',
          'Содержание автотранспорта',
        ],
      },
    ],
  },
  {
    name: 'Административные расходы',
    typeId: 2,
    groups: [
      {
        name: 'Договоры и профессиональные услуги',
        items: [
          'Аренда помещений и оборудования',
          'Юридические услуги',
          'Аудиторские услуги',
          'Услуги по обучению персонала',
          'Услуги по подбору персонала',
        ],
      },
      {
        name: 'Хозяйственные и представительские расходы',
        items: [
          'Канцелярские товары',
          'Расходные материалы для офиса',
          'Мягкий инвентарь и спецодежда',
          'Полиграфические услуги',
          'Представительские расходы',
        ],
      },
    ],
  },
  {
    name: 'Финансовые и прочие расходы',
    typeId: 2,
    groups: [
      {
        name: 'Финансовые расходы',
        items: [
          'Проценты по кредитам',
          'Банковское обслуживание',
          'Расходы по эквайрингу',
          'Курсовые разницы',
          'Расходы по страхованию',
        ],
      },
      {
        name: 'Прочие операционные расходы',
        items: [
          'Налоги и сборы',
          'Штрафы и пени',
          'Недостачи и потери',
          'Расходы прошлых периодов',
          'Прочие операционные расходы',
        ],
      },
    ],
  },
]

const subdivisionRoots = [
  {
    name: 'Администрация',
    groups: [
      {
        name: 'Руководство и управление',
        items: [
          'Администрация главного врача',
          'Заместители главного врача',
          'Юридическая служба',
          'Служба внутреннего контроля',
        ],
      },
      {
        name: 'Экономика и кадры',
        items: [
          'Планово-экономический отдел',
          'Бухгалтерия',
          'Отдел кадров',
        ],
      },
    ],
  },
  {
    name: 'Хирургические направления',
    groups: [
      {
        name: 'Операционная хирургия',
        items: [
          'Хирургическое отделение',
          'Травматология и ортопедия',
          'Нейрохирургия',
          'Урология',
        ],
      },
      {
        name: 'Специализированная хирургия',
        items: ['Гинекология', 'Офтальмология', 'Оториноларингология'],
      },
    ],
  },
  {
    name: 'Терапевтические направления',
    groups: [
      {
        name: 'Общая терапия',
        items: [
          'Терапевтическое отделение',
          'Кардиология',
          'Пульмонология',
          'Гастроэнтерология',
        ],
      },
      {
        name: 'Специализированная терапия',
        items: ['Неврология', 'Ревматология', 'Эндокринология'],
      },
    ],
  },
  {
    name: 'Диагностическая служба',
    groups: [
      {
        name: 'Лучевая диагностика',
        items: [
          'Рентгенология',
          'Компьютерная и МРТ-диагностика',
          'Ультразвуковая диагностика',
        ],
      },
      {
        name: 'Функциональная диагностика',
        items: [
          'Эндоскопия',
          'Кабинет ЭКГ',
          'Суточное мониторирование ЭКГ и давления',
          'Нейрофизиологические исследования',
        ],
      },
    ],
  },
  {
    name: 'Лабораторная служба',
    groups: [
      {
        name: 'Клиническая лаборатория',
        items: [
          'Клинико-диагностическая лаборатория',
          'Гематологическая лаборатория',
          'Биохимическая лаборатория',
          'Иммунологическая лаборатория',
        ],
      },
      {
        name: 'Молекулярная и микробиологическая диагностика',
        items: ['Микробиологическая лаборатория', 'ПЦР-лаборатория', 'Цитогенетическая лаборатория'],
      },
    ],
  },
  {
    name: 'Стационарная помощь',
    groups: [
      {
        name: 'Плановый стационар',
        items: ['Палатное терапевтическое отделение', 'Палатное хирургическое отделение', 'Дневной стационар'],
      },
      {
        name: 'Интенсивная помощь и неотложные потоки',
        items: [
          'Отделение анестезиологии-реанимации',
          'Приёмное отделение',
          'Отделение неотложной помощи',
          'Палата наблюдения и лечения',
        ],
      },
    ],
  },
  {
    name: 'Амбулаторная помощь',
    groups: [
      {
        name: 'Поликлиническое отделение',
        items: ['Поликлиника №1', 'Поликлиника №2', 'Детская поликлиника', 'Женская консультация'],
      },
      {
        name: 'Профилактика и специализированные кабинеты',
        items: ['Отделение профилактики', 'Отделение семейной медицины', 'Травмпункт'],
      },
    ],
  },
  {
    name: 'Реабилитация и восстановительная медицина',
    groups: [
      {
        name: 'Физическая реабилитация',
        items: ['Отделение лечебной физкультуры', 'Кабинет физиотерапии', 'Кабинет мануальной терапии'],
      },
      {
        name: 'Комплексная медицинская реабилитация',
        items: [
          'Отделение медицинской реабилитации',
          'Реабилитационный дневной центр',
          'Логопедический кабинет',
          'Кабинет психологической помощи',
        ],
      },
    ],
  },
  {
    name: 'Вспомогательные подразделения',
    groups: [
      {
        name: 'Снабжение и эксплуатация',
        items: [
          'Отдел материально-технического снабжения',
          'Складской комплекс',
          'Хозяйственная служба',
          'Служба эксплуатации зданий',
        ],
      },
      {
        name: 'Информационные и сервисные службы',
        items: [
          'Отдел информационных технологий',
          'Централизованный стерилизационный отдел',
          'Пищеблок',
          'Транспортная служба',
        ],
      },
    ],
  },
  {
    name: 'Региональные филиалы',
    groups: [
      {
        name: 'Западный регион',
        items: ['Филиал «Северо-Западный»', 'Поликлиника «Приморская»', 'Диагностический центр «Балтийский»'],
      },
      {
        name: 'Южный регион',
        items: ['Филиал «Южный»', 'Поликлиника «Речная»', 'Диагностический центр «Каскад»'],
      },
    ],
  },
]

const providedServiceRoots = [
  {
    name: 'Лабораторная диагностика',
    groups: [
      { name: 'Биохимические исследования', items: ['Общий белок', 'Глюкоза', 'Липидный профиль'] },
      { name: 'Гематологические исследования', items: ['Общий анализ крови', 'СОЭ', 'Коагулограмма'] },
    ],
  },
  {
    name: 'Инструментальная диагностика',
    groups: [
      { name: 'Ультразвуковые исследования', items: ['УЗИ органов брюшной полости', 'УЗИ сердца', 'УЗИ почек'] },
      { name: 'Лучевые исследования', items: ['Рентгенография грудной клетки', 'Компьютерная томография', 'Магнитно-резонансная томография'] },
    ],
  },
  {
    name: 'Консультативная помощь',
    groups: [
      { name: 'Терапевтические консультации', items: ['Приём терапевта', 'Диспансерный приём', 'Профилактический осмотр'] },
      { name: 'Хирургические консультации', items: ['Приём хирурга', 'Предоперационная консультация', 'Послеоперационный осмотр'] },
    ],
  },
  {
    name: 'Вспомогательные услуги',
    groups: [
      { name: 'Процедурные услуги', items: ['Внутривенная инфузия', 'Перевязка', 'Физиопроцедура'] },
      { name: 'Стерилизация', items: ['Стерилизация инструментов', 'Упаковка набора', 'Контроль стерильности'] },
    ],
  },
]

const bases = {
  organization: 'http://localhost:8082',
  register: 'http://localhost:8083',
  fixedExpenses: 'http://localhost:8084',
  articles: 'http://localhost:8085',
  serviceProvision: 'http://localhost:8087',
  incomeExpenses: 'http://localhost:8088',
  actualServices: 'http://localhost:8089',
  serviceCostCalculations: 'http://localhost:8091',
  actualServicesRegister: 'http://localhost:8092',
  expenseDistributionRegister: 'http://localhost:8093',
  financialReports: 'http://localhost:8094',
}

const databaseResets = [
  ['organization-db', 'organizations'],
  ['articles-db', 'articles'],
  ['register-db', 'registers'],
  ['fixed-expenses-db', 'fixed_expenses'],
  ['income-expenses-db', 'income_expenses'],
  ['service-provision-db', 'service_provision'],
  ['actual-service-quantities-db', 'actual_service_quantities'],
  ['actual-service-quantities-register-db', 'actual_service_quantities_register'],
  ['service-cost-calculations-db', 'service_cost_calculations'],
  ['expense-distribution-register-db', 'expense_distribution_register'],
  ['user-settings-db', 'user_settings'],
]

const applicationServices = [
  'client',
  'register',
  'fixed-expenses',
  'articles',
  'user-settings',
  'service-provision',
  'expense-distribution-register',
  'actual-service-quantities',
  'actual-service-quantities-register',
  'service-cost-calculations',
  'financial-reports',
  'income-expenses',
  'organization',
]

function runDocker(args, options = {}) {
  const result = spawnSync('docker', ['compose', ...args], {
    cwd: repositoryDirectory,
    encoding: 'utf8',
    maxBuffer: 20 * 1024 * 1024,
    ...options,
  })
  if (result.status !== 0) {
    throw new Error(
      `docker compose ${args.join(' ')} failed (${result.status}):\n${result.stderr || result.stdout}`,
    )
  }
  return result.stdout.trim()
}

function sleep(milliseconds) {
  return new Promise((resolve) => setTimeout(resolve, milliseconds))
}

function httpRequest(method, urlString, options = {}) {
  const url = new URL(urlString)
  const body = options.body === undefined
    ? undefined
    : typeof options.body === 'string'
      ? options.body
      : JSON.stringify(options.body)
  const headers = { ...(options.headers ?? {}) }
  if (body !== undefined && !Object.keys(headers).some((name) => name.toLowerCase() === 'content-length')) {
    headers['Content-Length'] = Buffer.byteLength(body)
  }
  return new Promise((resolve, reject) => {
    const request = http.request(
      {
        protocol: url.protocol,
        hostname: url.hostname,
        port: url.port || 80,
        path: `${url.pathname}${url.search}`,
        method,
        headers,
      },
      (response) => {
        const chunks = []
        response.on('data', (chunk) => chunks.push(chunk))
        response.on('end', () => {
          resolve({
            status: response.statusCode ?? 0,
            text: Buffer.concat(chunks).toString('utf8'),
          })
        })
      },
    )
    request.setTimeout(30_000, () => {
      request.destroy(new Error(`HTTP timeout: ${method} ${urlString}`))
    })
    request.on('error', reject)
    if (body !== undefined) request.write(body)
    request.end()
  })
}

async function waitFor(description, action, predicate, timeoutMilliseconds = 120_000) {
  const deadline = Date.now() + timeoutMilliseconds
  let lastError
  while (Date.now() < deadline) {
    try {
      const value = await action()
      if (predicate(value)) return value
    } catch (error) {
      lastError = error
    }
    await sleep(1_000)
  }
  const suffix = lastError ? `: ${lastError.message}` : ''
  throw new Error(`Не дождались состояния «${description}»${suffix}`)
}

async function waitForServices() {
  const healthUrls = [
    'http://localhost:8081/health',
    'http://localhost:8082/health',
    'http://localhost:8083/health',
    'http://localhost:8084/health',
    'http://localhost:8085/health',
    'http://localhost:8086/health',
    'http://localhost:8087/health',
    'http://localhost:8088/health',
    'http://localhost:8089/health',
    'http://localhost:8091/health',
    'http://localhost:8092/health',
    'http://localhost:8093/health',
    'http://localhost:8094/health',
  ]
  await waitFor(
    'все сервисы готовы',
    async () => {
      const statuses = await Promise.all(
        healthUrls.map(async (url) => {
          const response = await httpRequest('GET', url)
          return response.status
        }),
      )
      return statuses.every((status) => status >= 200 && status < 300)
    },
    Boolean,
    180_000,
  )
}

async function resetOperationalData() {
  console.log('Остановка прикладных сервисов…')
  runDocker(['stop', ...applicationServices])

  console.log('Очистка схем баз данных микросервисов…')
  for (const [container, database] of databaseResets) {
    runDocker([
      'exec',
      '-T',
      container,
      'psql',
      '-v',
      'ON_ERROR_STOP=1',
      '-U',
      'postgres',
      '-d',
      database,
      '-c',
      'DROP SCHEMA IF EXISTS public CASCADE; CREATE SCHEMA public; GRANT ALL ON SCHEMA public TO postgres;',
    ])
  }

  console.log('Очистка Redis и Kafka…')
  runDocker(['exec', '-T', 'redis', 'redis-cli', 'FLUSHALL'])
  const topics = runDocker([
    'exec',
    '-T',
    'kafka',
    'kafka-topics',
    '--bootstrap-server',
    'kafka:9092',
    '--list',
  ])
    .split(/\r?\n/)
    .map((topic) => topic.trim())
    .filter((topic) => topic.startsWith('economist.'))
  for (const topic of topics) {
    runDocker([
      'exec',
      '-T',
      'kafka',
      'kafka-topics',
      '--bootstrap-server',
      'kafka:9092',
      '--delete',
      '--topic',
      topic,
    ])
  }

  console.log('Запуск сервисов и применение миграций…')
  runDocker(['up', '-d', '--no-build'])
  await waitForServices()
}

let accessToken = ''

async function authenticate() {
  const response = await httpRequest('POST', 'http://localhost:8090/connect/token', {
    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
    body: new URLSearchParams({
      grant_type: 'client_credentials',
      client_id: 'economist-service',
      client_secret: 'economist-service-secret',
      scope: 'api',
    }).toString(),
  })
  if (response.status < 200 || response.status >= 300) {
    throw new Error(`Не удалось получить сервисный токен: HTTP ${response.status}`)
  }
  const payload = JSON.parse(response.text)
  accessToken = payload.access_token
}

async function api(method, base, requestPath, body) {
  const response = await httpRequest(method, `${base}${requestPath}`, {
    headers: {
      Authorization: `Bearer ${accessToken}`,
      ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
    },
    body,
  })
  if (response.status < 200 || response.status >= 300) {
    throw new Error(`${method} ${base}${requestPath}: HTTP ${response.status} ${response.text}`)
  }
  return response.text ? JSON.parse(response.text) : null
}

async function inBatches(items, batchSize, action) {
  for (let index = 0; index < items.length; index += batchSize) {
    const batch = items.slice(index, index + batchSize)
    await Promise.all(batch.map((item, batchIndex) => action(item, index + batchIndex)))
    if (index > 0 && index % (batchSize * 10) === 0) {
      console.log(`  обработано ${Math.min(index, items.length)} из ${items.length}`)
    }
  }
}

function round(value, digits = 2) {
  const factor = 10 ** digits
  return Math.round((value + Number.EPSILON) * factor) / factor
}

function createSeededRandom(seedValue) {
  let state = seedValue >>> 0
  return () => {
    state += 0x6d2b79f5
    let value = state
    value = Math.imul(value ^ (value >>> 15), value | 1)
    value ^= value + Math.imul(value ^ (value >>> 7), value | 61)
    return ((value ^ (value >>> 14)) >>> 0) / 4294967296
  }
}

const random = createSeededRandom(seed)

function randomInt(min, max) {
  return Math.floor(random() * (max - min + 1)) + min
}

function randomFloat(min, max, digits = 2) {
  return round(min + random() * (max - min), digits)
}

function randomBoolean(probability) {
  return random() < probability
}

function randomChoice(items) {
  return items[randomInt(0, items.length - 1)]
}

function randomLogUniform(min, max, digits = 2) {
  const logMin = Math.log(min)
  const logMax = Math.log(max)
  return round(Math.exp(logMin + random() * (logMax - logMin)), digits)
}

function shuffle(items) {
  const result = [...items]
  for (let index = result.length - 1; index > 0; index -= 1) {
    const swapIndex = randomInt(0, index)
    ;[result[index], result[swapIndex]] = [result[swapIndex], result[index]]
  }
  return result
}

function splitAmount(total, count) {
  const roundedTotal = round(total)
  if (count === 1) return [roundedTotal]
  const weights = Array.from(
    { length: count },
    () => 0.2 + Math.pow(random(), 1.65) * 1.8,
  )
  const weightSum = weights.reduce((sum, weight) => sum + weight, 0)
  const values = weights.slice(0, -1).map((weight) =>
    Math.max(0.01, round((roundedTotal * weight) / weightSum)),
  )
  const allocated = values.reduce((sum, value) => sum + value, 0)
  values.push(Math.max(0.01, round(roundedTotal - allocated)))
  return values
}

function monthDate(month, day) {
  return `${targetYear}-${String(month).padStart(2, '0')}-${String(day).padStart(2, '0')}`
}

async function createArticles() {
  console.log('Создание иерархии статей…')
  const incomeArticles = []
  const expenseArticles = []
  for (const rootData of articleRoots) {
    const root = await api('POST', bases.articles, '/api/income-expenses-items', {
      name: rootData.name,
      isFolder: true,
    })
    for (const groupData of rootData.groups) {
      const group = await api('POST', bases.articles, '/api/income-expenses-items', {
        name: groupData.name,
        isFolder: true,
        parentId: root.id,
      })
      for (const itemName of groupData.items) {
        const item = await api('POST', bases.articles, '/api/income-expenses-items', {
          name: itemName,
          isFolder: false,
          typeId: rootData.typeId,
          parentId: group.id,
        })
        const entry = {
          ...item,
          rootName: rootData.name,
          typeId: rootData.typeId,
        }
        if (rootData.typeId === 1) incomeArticles.push(entry)
        else expenseArticles.push(entry)
      }
    }
  }
  if (incomeArticles.length !== 40 || expenseArticles.length !== 60) {
    throw new Error(`Ожидалось 40 доходных и 60 расходных статей, получено ${incomeArticles.length} и ${expenseArticles.length}`)
  }
  return { incomeArticles, expenseArticles }
}

async function createSubdivisions() {
  console.log('Создание иерархии подразделений…')
  const subdivisions = []
  for (const rootData of subdivisionRoots) {
    const root = await api('POST', bases.organization, '/api/subdivision', {
      name: rootData.name,
      isFolder: true,
    })
    for (const groupData of rootData.groups) {
      const group = await api('POST', bases.organization, '/api/subdivision', {
        name: groupData.name,
        isFolder: true,
        parentId: root.id,
      })
      for (const itemName of groupData.items) {
        const item = await api('POST', bases.organization, '/api/subdivision', {
          name: itemName,
          isFolder: false,
          parentId: group.id,
          description: `Тестовое подразделение группы «${groupData.name}»`,
        })
        subdivisions.push({
          ...item,
          rootName: rootData.name,
          groupName: groupData.name,
          order: subdivisions.length,
          scaleFactor: randomFloat(0.55, 1.85),
          activityFactor: randomFloat(0.65, 1.45),
        })
      }
    }
  }
  if (subdivisions.length !== 70) {
    throw new Error(`Ожидалось 70 подразделений, получено ${subdivisions.length}`)
  }
  return subdivisions
}

async function createProvidedServices() {
  console.log('Создание справочника оказанных услуг…')
  const services = []
  for (const rootData of providedServiceRoots) {
    const root = await api('POST', bases.actualServices, '/api/provided-services', {
      name: rootData.name,
      isFolder: true,
    })
    for (const groupData of rootData.groups) {
      const group = await api('POST', bases.actualServices, '/api/provided-services', {
        name: groupData.name,
        isFolder: true,
        parentId: root.id,
      })
      for (const serviceName of groupData.items) {
        const service = await api('POST', bases.actualServices, '/api/provided-services', {
          name: serviceName,
          isFolder: false,
          parentId: group.id,
        })
        services.push(service)
      }
    }
  }
  return services
}

async function createCharacteristicsAndDocuments(subdivisions) {
  console.log('Создание характеристик подразделений…')
  const definitions = [
    {
      name: 'Площадь',
      unit: 'м²',
      value: (subdivision) => round(
        subdivision.scaleFactor * randomFloat(140, 420)
          + randomFloat(15, 650),
        2,
      ),
    },
    {
      name: 'Численность персонала',
      unit: 'чел.',
      value: (subdivision) => Math.max(
        5,
        Math.round(subdivision.scaleFactor * randomFloat(8, 38) + randomInt(0, 35)),
      ),
    },
    {
      name: 'Коэффициент загрузки',
      unit: '%',
      value: () => round(randomFloat(32, 98), 2),
    },
  ]
  const characteristics = []
  for (const definition of definitions) {
    const created = await api(
      'POST',
      bases.organization,
      '/api/subdivision-characteristics',
      { name: definition.name, unit: definition.unit },
    )
    characteristics.push({ ...created, value: definition.value })
  }
  for (const characteristic of characteristics) {
    await api(
      'POST',
      bases.organization,
      '/api/subdivision-characteristic-documents',
      {
        effectiveDate: characteristicEffectiveDate,
        lines: subdivisions.map((subdivision) => ({
          subdivisionId: subdivision.id,
          characteristicId: characteristic.id,
          value: characteristic.value(subdivision),
        })),
      },
    )
  }
  return characteristics
}

async function createIncomeAndExpenseDocuments(
  subdivisions,
  incomeArticles,
  expenseArticles,
  servicePlansByMonth,
) {
  console.log('Создание документов доходов и расходов…')
  const payloads = []
  const expectedLinesByMonth = new Map(targetMonths.map((month) => [month, 0]))

  function createDocument(subdivision, typeId, day, total, articles) {
    const count = Math.min(
      articles.length,
      typeId === 1 ? randomInt(2, 8) : randomInt(3, 10),
    )
    const selectedArticles = shuffle(articles).slice(0, count)
    const amounts = splitAmount(total, count)
    return {
      subdivisionId: subdivision.id,
      typeId,
      operationDate: monthDate(currentMonth, day),
      lines: selectedArticles.map((article, index) => ({
        articleId: article.id,
        amount: amounts[index],
      })),
    }
  }

  let currentMonth
  for (const [monthIndex, month] of targetMonths.entries()) {
    currentMonth = month
    const monthTrend = 1 + monthIndex * 0.065 + randomFloat(-0.035, 0.035)
    const sourceOrders = new Set(
      servicePlansByMonth
        .find((entry) => entry.month === month)
        .plans.map((plan) => plan.source.order),
    )
    for (const subdivision of subdivisions) {
      const isSource = sourceOrders.has(subdivision.order)
      const hasIncome = isSource
        ? randomBoolean(0.68)
        : randomBoolean(0.84)
      const hasExpense = isSource || randomBoolean(0.9)
      const scale = subdivision.scaleFactor * subdivision.activityFactor * monthTrend
      let incomeTotal = null
      let expenseTotal = null

      if (hasIncome) {
        incomeTotal = randomLogUniform(48_000, 390_000) * scale
        if (randomBoolean(0.09)) {
          incomeTotal *= randomFloat(2.1, 4.8)
        }
        incomeTotal = round(incomeTotal)
        const document = createDocument(
          subdivision,
          1,
          randomInt(3, 17),
          incomeTotal,
          incomeArticles,
        )
        payloads.push(document)
        expectedLinesByMonth.set(
          month,
          expectedLinesByMonth.get(month) + document.lines.length,
        )
      }

      if (hasExpense) {
        if (isSource && incomeTotal !== null && randomBoolean(0.8)) {
          expenseTotal = incomeTotal * randomFloat(1.08, 1.58)
        } else if (incomeTotal !== null) {
          expenseTotal = incomeTotal * randomFloat(0.34, 1.24)
        } else if (isSource) {
          expenseTotal = randomLogUniform(140_000, 760_000) * scale
        } else {
          expenseTotal = randomLogUniform(32_000, 430_000) * scale
        }
        if (randomBoolean(0.08)) {
          expenseTotal *= randomFloat(1.7, 3.4)
        }
        expenseTotal = round(Math.max(1_000, expenseTotal))
        const document = createDocument(
          subdivision,
          2,
          randomInt(11, 25),
          expenseTotal,
          expenseArticles,
        )
        payloads.push(document)
        expectedLinesByMonth.set(
          month,
          expectedLinesByMonth.get(month) + document.lines.length,
        )
      }

      if (!hasIncome && !hasExpense) {
        const forceIncome = randomBoolean(0.5)
        const document = createDocument(
          subdivision,
          forceIncome ? 1 : 2,
          randomInt(8, 22),
          randomLogUniform(25_000, 280_000) * scale,
          forceIncome ? incomeArticles : expenseArticles,
        )
        payloads.push(document)
        expectedLinesByMonth.set(
          month,
          expectedLinesByMonth.get(month) + document.lines.length,
        )
      }

      if (incomeTotal !== null && randomBoolean(0.16)) {
        const extra = createDocument(
          subdivision,
          1,
          randomInt(18, 27),
          round(incomeTotal * randomFloat(0.08, 0.42)),
          incomeArticles,
        )
        payloads.push(extra)
        expectedLinesByMonth.set(
          month,
          expectedLinesByMonth.get(month) + extra.lines.length,
        )
      }

      if (expenseTotal !== null && randomBoolean(0.18)) {
        const extra = createDocument(
          subdivision,
          2,
          randomInt(23, 28),
          round(expenseTotal * randomFloat(0.09, 0.48)),
          expenseArticles,
        )
        payloads.push(extra)
        expectedLinesByMonth.set(
          month,
          expectedLinesByMonth.get(month) + extra.lines.length,
        )
      }
    }
  }
  await inBatches(payloads, 10, (payload) =>
    api('POST', bases.incomeExpenses, '/api/income-expenses-inputs', payload),
  )
  return {
    documentCount: payloads.length,
    expectedLinesByMonth,
  }
}

function createServicePlansForMonth(subdivisions) {
  const sourceCandidates = shuffle(
    Array.from({ length: subdivisions.length - 11 }, (_, index) => index),
  )
  const sourceCount = randomInt(10, 15)
  const plans = sourceCandidates.slice(0, sourceCount).map((sourceOrder) => {
    const source = subdivisions[sourceOrder]
    const availableRecipients = subdivisions.slice(sourceOrder + 1)
    const recipientCount = randomInt(2, Math.min(6, availableRecipients.length))
    return {
      source,
      recipients: shuffle(availableRecipients).slice(0, recipientCount),
      distributionMethodId: randomBoolean(0.58) ? 2 : 1,
    }
  })

  plans.slice(0, 2).forEach((plan) => {
    plan.distributionMethodId = 2
  })
  return plans
}

async function createServiceProvisionDocuments(servicePlansByMonth) {
  console.log('Создание документов оказания услуг подразделениям…')
  const payloads = []
  for (const { month, plans } of servicePlansByMonth) {
    for (const plan of plans) {
      payloads.push({
        executorSubdivisionId: plan.source.id,
        distributionMethodId: plan.distributionMethodId,
        periodMonth: monthDate(month, 1),
        recipientSubdivisionIds: plan.recipients.map((recipient) => recipient.id),
      })
    }
  }
  await inBatches(payloads, 10, (payload) =>
    api(
      'POST',
      bases.serviceProvision,
      '/api/subdivision-service-provision-documents',
      payload,
    ),
  )
  return payloads.length
}

async function createActualServiceDocuments(providedServices, servicePlansByMonth) {
  console.log('Создание документов фактического оказания услуг…')
  const payloads = []
  for (const { month, plans } of servicePlansByMonth) {
    for (const plan of plans.filter((item) => item.distributionMethodId === 2)) {
      payloads.push({
        periodMonth: monthDate(month, 1),
        sourceSubdivisionId: plan.source.id,
        providedServiceId: randomChoice(providedServices).id,
        lines: plan.recipients.map((recipient) => ({
          recipientSubdivisionId: recipient.id,
          quantity: round(
            randomLogUniform(0.75, 58, 4) * Math.sqrt(recipient.scaleFactor)
              + randomFloat(0.1, 2.5, 4),
            4,
          ),
        })),
      })
    }
  }
  await inBatches(payloads, 8, (payload) =>
    api(
      'POST',
      bases.actualServices,
      '/api/actual-service-quantity-documents',
      payload,
    ),
  )
  return payloads.length
}

async function createConditionallyFixedExpenses(subdivisions, expenseArticles) {
  console.log('Создание условно-постоянных расходов…')
  const characteristics = await api(
    'GET',
    bases.organization,
    '/api/subdivision-characteristics',
  )
  const allocationCharacteristics = characteristics.filter((item) =>
    ['Площадь', 'Численность персонала'].includes(item.name),
  )
  const overheadArticleNames = new Set([
    'Аренда помещений и оборудования',
    'Электроэнергия',
    'Теплоснабжение',
    'Текущий ремонт зданий',
    'Охрана и пожарная безопасность',
    'Вывоз медицинских отходов',
  ])
  const overheadArticles = expenseArticles.filter((item) =>
    overheadArticleNames.has(item.name),
  )
  const payloads = []
  const expectedLinesByMonth = new Map(targetMonths.map((month) => [month, 0]))
  for (const month of targetMonths) {
    const articles = shuffle(overheadArticles).slice(0, 2)
    const documentConfigs = [
      {
        operationDate: monthDate(month, randomInt(16, 22)),
        article: articles[0],
        characteristic: randomChoice(allocationCharacteristics),
        totalAmount: randomLogUniform(1_800_000, 7_500_000),
        subdivisionCount: randomInt(44, 70),
      },
      {
        operationDate: monthDate(month, randomInt(23, 28)),
        article: articles[1],
        characteristic: randomChoice(allocationCharacteristics),
        totalAmount: randomLogUniform(850_000, 4_600_000),
        subdivisionCount: randomInt(36, 68),
      },
    ]
    for (const config of documentConfigs) {
      const recipientIds = shuffle(subdivisions)
        .slice(0, config.subdivisionCount)
        .map((item) => item.id)
      payloads.push({
        operationDate: config.operationDate,
        articleId: config.article.id,
        characteristicId: config.characteristic.id,
        totalAmount: config.totalAmount,
        subdivisionIds: recipientIds,
      })
      expectedLinesByMonth.set(
        month,
        expectedLinesByMonth.get(month) + recipientIds.length,
      )
    }
  }
  await inBatches(payloads, 3, (payload) =>
    api(
      'POST',
      bases.fixedExpenses,
      '/api/conditionally-fixed-expense-documents',
      payload,
    ),
  )
  return {
    documentCount: payloads.length,
    expectedLinesByMonth,
  }
}

async function waitForProjections(
  expectedRegisterLinesByMonth,
  expectedDistributionPairsByMonth,
) {
  console.log('Ожидание асинхронного заполнения регистров…')
  for (const month of targetMonths) {
    await waitFor(
      `регистр доходов и расходов за ${month}.${targetYear}`,
      () =>
        api(
          'GET',
          bases.register,
          `/api/workspaces/income-expenses-register?year=${targetYear}&month=${month}`,
        ),
      (workspace) =>
        workspace.entries.length >= (expectedRegisterLinesByMonth.get(month) ?? 1),
    )
    await waitFor(
      `регистр распределения расходов за ${month}.${targetYear}`,
      () =>
        api(
          'GET',
          bases.expenseDistributionRegister,
          `/api/workspaces/expense-distribution-register?year=${targetYear}&month=${month}`,
        ),
      (workspace) =>
        workspace.entries.length >= (expectedDistributionPairsByMonth.get(month) ?? 1),
    )
  }
}

async function runServiceCostCalculations() {
  console.log('Запуск расчёта стоимости услуг за три месяца…')
  const processedDocuments = []
  for (const month of targetMonths) {
    const document = await api(
      'POST',
      bases.serviceCostCalculations,
      '/api/service-cost-calculation-documents',
      { periodMonth: monthDate(month, 1) },
    )
    await api(
      'POST',
      bases.serviceCostCalculations,
      `/api/service-cost-calculation-documents/${document.id}/processing`,
    )
    const processed = await waitFor(
      `обработка расчёта стоимости услуг за ${month}.${targetYear}`,
      () =>
        api(
          'GET',
          bases.serviceCostCalculations,
          `/api/service-cost-calculation-documents/${document.id}`,
        ),
      (current) => current.statusId === 3,
      180_000,
    )
    processedDocuments.push(processed)
    console.log(`  ${processed.documentNumber}: ${processed.statusName}`)
  }
  return processedDocuments
}

async function validateResult() {
  console.log('Проверка итоговых наборов данных…')
  const [articles, subdivisions, hierarchy, ...reports] = await Promise.all([
    api('GET', bases.articles, '/api/income-expenses-items'),
    api('GET', bases.organization, '/api/subdivision'),
    api('GET', bases.organization, '/api/workspaces/subdivision-hierarchy'),
    ...targetMonths.map((month) =>
      api(
        'GET',
        bases.financialReports,
        `/api/workspaces/financial-reports?year=${targetYear}&month=${month}`,
      ),
    ),
  ])
  const report = reports[reports.length - 1]
  const summary = {
    seed,
    articleLeaves: articles.filter((item) => !item.isFolder).length,
    articleFolders: articles.filter((item) => item.isFolder).length,
    subdivisionLeaves: subdivisions.filter((item) => !item.isFolder).length,
    subdivisionFolders: subdivisions.filter((item) => item.isFolder).length,
    rootSubdivisionGroups: hierarchy.children.length,
    reportPeriod: `${report.year}-${String(report.month).padStart(2, '0')}`,
    reportFinancialResult: report.summary.financialResult,
    reportQualityIssues: report.qualityControl.issues.length,
    monthlyFinancialResults: Object.fromEntries(
      reports.map((item) => [
        `${item.year}-${String(item.month).padStart(2, '0')}`,
        item.summary.financialResult,
      ]),
    ),
  }
  if (
    summary.articleLeaves !== 100
    || summary.subdivisionLeaves !== 70
    || summary.rootSubdivisionGroups !== 10
  ) {
    throw new Error(`Набор данных не прошёл проверку: ${JSON.stringify(summary)}`)
  }
  console.log(JSON.stringify(summary, null, 2))
}

function validateCatalogs() {
  const articleLeaves = articleRoots.flatMap((root) =>
    root.groups.flatMap((group) => group.items),
  )
  const subdivisionLeaves = subdivisionRoots.flatMap((root) =>
    root.groups.flatMap((group) => group.items),
  )
  const subdivisionFolders = subdivisionRoots.flatMap((root) => [
    root.name,
    ...root.groups.map((group) => group.name),
  ])
  if (articleRoots.length !== 10 || articleLeaves.length !== 100) {
    throw new Error('Каталог статей не соответствует требованиям: 10 корневых групп и 100 статей.')
  }
  if (new Set(articleLeaves).size !== articleLeaves.length) {
    throw new Error('В каталоге статей обнаружены повторяющиеся наименования.')
  }
  if (subdivisionRoots.length !== 10 || subdivisionLeaves.length !== 70) {
    throw new Error('Каталог подразделений не соответствует требованиям: 10 корневых групп и 70 подразделений.')
  }
  if (new Set(subdivisionLeaves).size !== subdivisionLeaves.length) {
    throw new Error('В каталоге подразделений обнаружены повторяющиеся наименования.')
  }
  if (new Set(subdivisionFolders).size !== subdivisionFolders.length) {
    throw new Error('В группах подразделений обнаружены повторяющиеся наименования.')
  }
}

async function main() {
  validateCatalogs()
  if (validateOnly) {
    console.log('Каталоги валидны: 10 корневых групп статей, 100 статей; 10 корневых групп подразделений, 70 подразделений.')
    return
  }
  console.log(`Seed: ${seed}`)
  console.log(`Для повторения запуска: node scripts/seed-test-data.mjs --seed=${seed}`)
  if (!skipReset) {
    await resetOperationalData()
  } else {
    console.log('Очистка пропущена (--no-reset).')
    await waitForServices()
  }
  await authenticate()
  const { incomeArticles, expenseArticles } = await createArticles()
  const subdivisions = await createSubdivisions()
  const providedServices = await createProvidedServices()
  const servicePlansByMonth = targetMonths.map((month) => ({
    month,
    plans: createServicePlansForMonth(subdivisions),
  }))
  await createCharacteristicsAndDocuments(subdivisions)
  const incomeExpenseResult = await createIncomeAndExpenseDocuments(
    subdivisions,
    incomeArticles,
    expenseArticles,
    servicePlansByMonth,
  )
  const serviceProvisionDocuments = await createServiceProvisionDocuments(
    servicePlansByMonth,
  )
  const actualServiceDocuments = await createActualServiceDocuments(
    providedServices,
    servicePlansByMonth,
  )
  const fixedExpenseResult = await createConditionallyFixedExpenses(
    subdivisions,
    expenseArticles,
  )
  const expectedRegisterLinesByMonth = new Map(
    incomeExpenseResult.expectedLinesByMonth,
  )
  for (const [month, expectedLines] of fixedExpenseResult.expectedLinesByMonth) {
    expectedRegisterLinesByMonth.set(
      month,
      (expectedRegisterLinesByMonth.get(month) ?? 0) + expectedLines,
    )
  }
  const expectedDistributionPairsByMonth = new Map(
    servicePlansByMonth.map(({ month, plans }) => [
      month,
      new Set(
        plans.flatMap((plan) =>
          plan.recipients.map((recipient) => `${plan.source.id}:${recipient.id}`),
        ),
      ).size,
    ]),
  )
  await waitForProjections(
    expectedRegisterLinesByMonth,
    expectedDistributionPairsByMonth,
  )
  const calculations = await runServiceCostCalculations()
  await sleep(2_000)
  await validateResult()
  console.log('\nГотово:')
  console.log(`  seed: ${seed}`)
  console.log(`  документов доходов и расходов: ${incomeExpenseResult.documentCount}`)
  console.log(`  документов оказания услуг подразделениям: ${serviceProvisionDocuments}`)
  console.log(`  документов фактического оказания услуг: ${actualServiceDocuments}`)
  console.log(`  условно-постоянных расходов: ${fixedExpenseResult.documentCount}`)
  console.log(`  расчётов стоимости услуг: ${calculations.length}`)
}

main().catch((error) => {
  console.error(error.stack || error)
  process.exitCode = 1
})
