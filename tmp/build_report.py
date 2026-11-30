from pathlib import Path
from docx import Document
from docx.shared import Pt, Cm, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from PIL import Image

out=Path('output/documents'); out.mkdir(parents=True,exist_ok=True)
d=Document(); s=d.sections[0]
s.page_width=Cm(21); s.page_height=Cm(29.7)
s.top_margin=Cm(2); s.bottom_margin=Cm(2); s.left_margin=Cm(2); s.right_margin=Cm(2)
for name in ['Normal','Title','Heading 1','Heading 2','Caption']:
 st=d.styles[name]; st.font.name='Times New Roman'; st.font.size=Pt(12); st.font.color.rgb=RGBColor(0,0,0)
 st.element.rPr.rFonts.set(qn('w:eastAsia'),'Times New Roman')
 st.paragraph_format.space_after=Pt(6)
d.styles['Normal'].paragraph_format.alignment=WD_ALIGN_PARAGRAPH.JUSTIFY
d.styles['Normal'].paragraph_format.line_spacing=1.15
d.styles['Normal'].paragraph_format.first_line_indent=Cm(1.25)

def p(t='',align=None,bold=False,after=6,before=0):
 a=d.add_paragraph(); a.paragraph_format.space_after=Pt(after); a.paragraph_format.space_before=Pt(before)
 if align is not None: a.alignment=align; a.paragraph_format.first_line_indent=Cm(0)
 a.add_run(t).bold=bold
 return a
def head(t):
 a=d.add_paragraph(t,'Heading 1'); a.paragraph_format.first_line_indent=Cm(0); a.paragraph_format.keep_with_next=True
def page(t): d.add_page_break(); head(t)
imgs=['b3852130-721f-4e7a-8744-aacfe648c55b','8771f3ec-5087-4b1c-a048-571c8c27c19e','6bd620bb-6489-41ab-827a-87ec1b7357be','b7edcf4f-2075-47ae-ada3-2d229c1a9f2a','b65d6f1c-a1a0-42e9-b90c-fa5d67ff9027','754b17d8-647d-4be6-ab50-149de9a8b973','ecb33698-d61f-4b74-a94c-20a01e3dd82d','a4dd4e1e-9f25-499a-9e42-4e0096817827','14102f69-3579-4c09-b41a-fdf20ec13c72','d017e56c-a5b8-4a8f-8d0b-705abf029adb']
figure_number=0
def fig(i,caption,width=17):
 global figure_number
 figure_number += 1
 path=Path('C:/Users/ASUS/AppData/Local/Temp')/('codex-clipboard-'+imgs[i-1]+'.png')
 a=p('',WD_ALIGN_PARAGRAPH.CENTER,after=3); a.paragraph_format.keep_with_next=True
 a.add_run().add_picture(str(path),width=Cm(width))
 a=d.add_paragraph('Рисунок '+str(figure_number)+' – '+caption,'Caption'); a.alignment=WD_ALIGN_PARAGRAPH.CENTER
 a.paragraph_format.first_line_indent=Cm(0)

C=WD_ALIGN_PARAGRAPH.CENTER
p('Міністерство освіти і науки України',C,after=0)
p('Львівський національний університет імені Івана Франка',C)
p("Факультет електроніки та комп’ютерних технологій",C,before=18,after=0)
p('Кафедра системного проєктування',C)
a=d.add_paragraph('Звіт','Title'); a.alignment=C; a.paragraph_format.space_before=Pt(85)
p('про виконання лабораторної роботи № 3',C)
p('з курсу «Крос-платформне програмування»',C,before=12)
p('EF Core + SQLite: міграції, зв’язок 1:N,\nзаміна файлового сховища',C,bold=True,before=10)
p('Предметна область: «Замовлення»',C,before=12)
a=p('Виконала: студентка групи ФЕІ-36\nКозікова Дар’я\n\nПеревірив: асистент Левуш П. Н.',WD_ALIGN_PARAGRAPH.LEFT,before=60)
a.paragraph_format.left_indent=Cm(8.5)
p('Львів 2026',C,before=65)

page('Мета роботи та організація проєкту')
p('Мета роботи – перевести API предметної області «Замовлення» на постійне сховище SQLite за допомогою Entity Framework Core, зберегти HTTP-маршрути й контракти та забезпечити відтворення структури бази через міграції.')
p('У ході роботи я створила окремий проєкт Infrastructure. Він містить моделі зберігання, контекст бази даних AppDbContext, реалізацію EfOrderStore та міграції. Core містить доменні типи й інтерфейси сховищ та не залежить від EF Core. API підключає конкретну реалізацію через контейнер залежностей.')
fig(1,'Структура проєкту Infrastructure',6)
p('Для доступу до SQLite я використала Microsoft.EntityFrameworkCore.Sqlite, а для інструментів міграцій – Microsoft.EntityFrameworkCore.Design. Контекст зареєстровано через AddDbContext, сховище – через AddScoped за інтерфейсами IOrderStore та IAsyncOrderStore.')
head('Конфігурація підключення')
p('Рядок підключення отримується з ConnectionStrings:AppDb. Стандартне значення – Data Source=data/app.db. Відносний шлях перетворюється на абсолютний через Path.GetFullPath від ContentRootPath. Каталог створюється через Directory.CreateDirectory.')
p('Для читання без подальшого редагування застосовано AsNoTracking. Зміни записуються через SaveChanges або SaveChangesAsync. Моделі OrderRow і OrderLineRow перетворюються на доменні об’єкти зі збереженням перевірок Order.Create, AddLine, Confirm і Cancel.')

page('Відновлення інструментів і застосування міграції')
p('Я відновила локальний інструмент dotnet-ef командою dotnet tool restore та перевірила його версію: 10.0.15. Команда migrations list показала міграцію 20261130121106_InitialCreate.')
fig(2,'Відновлення dotnet-ef та перегляд міграцій')
p('Для перевірки відтворення схеми я застосувала database update до нового окремого SQLite-файлу в тимчасовому каталозі. Це дозволило перевірити міграцію без видалення робочих даних API.')
fig(3,'Запуск database update для нової бази')

page('Створення таблиць і зв’язку один до багатьох')
p('Міграція створила таблиці Orders та OrderLines. Первинний ключ Orders – текстовий Id. Таблиця OrderLines має числовий первинний ключ Id та зовнішній ключ OrderId, який посилається на Orders.Id. Для зв’язку налаштовано каскадне видалення.')
fig(4,'SQL створення таблиць і успішне завершення міграції')
p('У Orders зберігаються Id, CustomerId, Status і CreatedAt. У OrderLines зберігаються Id, OrderId, ProductId, Name, Price та Quantity. Сума визначається з рядків як сума добутків ціни на кількість, а не зберігається окремим полем.')
p('Міграція також створила індекс IX_OrderLines_OrderId і записала застосовану версію в __EFMigrationsHistory. Повідомлення Done підтвердило успішне завершення команди.')

page('Перегляд даних у SQLite')
p('Я відкрила робочу базу в переглядачі SQLite. У ній наявні таблиці Orders, OrderLines та __EFMigrationsHistory. У таблиці позицій видно OrderId, що пов’язує кожну позицію з відповідним замовленням.')
fig(5,'Таблиці SQLite та записи OrderLines')
p('Після створення контрольного замовлення у таблиці Orders з’явився запис ORD-0091bd для клієнта CUST-LAB11 зі статусом Draft. Це підтверджує запис даних із HTTP API до SQLite.')
fig(9,'Контрольне замовлення у таблиці Orders')

page('Створення замовлення через HTTP API')
p('Для запуску API я використала команду dotnet run --project src/Api --launch-profile http. У режимі Development під час старту перевіряються та застосовуються міграції.')
fig(6,'Запуск API з профілем http')
p('У Scalar я виконала POST /api/orders: клієнт CUST-LAB11, товар P-LAB11 «Клавіатура», ціна 500 грн, кількість 2. API повернув 201 Created і згенерований ідентифікатор ORD-0091bd. Розрахована сума становить 1000 грн.')
fig(7,'POST замовлення та відповідь 201 Created')

page('Перевірка збереження замовлення')
p('Перевірка збереження між запусками передбачає зупинку API, повторний запуск із тим самим рядком підключення та отримання раніше створеного замовлення. Для читання контрольного запису я виконала GET /api/orders/{id} з параметром ORD-0091bd.')
fig(8,'Отримання контрольного замовлення за ідентифікатором')
p('API повернув 200 OK. У відповіді збереглися клієнт CUST-LAB11, статус Draft, товар «Клавіатура», кількість 2 та сума 1000 грн. Значення CreatedAt збігається зі значенням у відповіді POST: 2026-11-30T17:34:15.4558987Z. Отримана відповідь узгоджується із записом у таблиці Orders та результатом створення замовлення.')
head('Чому використано міграції')
p('Міграції зберігають послідовність змін структури бази. Метод Up застосовує зміни, Down описує їх скасування, а __EFMigrationsHistory містить перелік застосованих версій. EnsureCreated створює схему без такої історії, тому для подальшого розвитку цього проєкту я використала міграції.')

page('Збереження результатів у Git та висновок')
p('Я перевірила стан репозиторію командами git status --short, git ls-files та git check-ignore. Файли InitialCreate і знімок моделі відстежуються Git. Файли *.db, *.db-shm і *.db-wal не входять до відстежуваних файлів, а робоча база ігнорується.')
fig(10,'Перевірка міграцій, ігнорування бази та коміту lab11')
p('На наведеному зображенні git status --short не виводить змін, а останній коміт має назву lab11: complete та ідентифікатор cd37587. Позначки HEAD → main та origin/main указують на цей самий коміт.')
head('Висновок')
p('Під час виконання роботи я реалізувала постійне сховище замовлень на SQLite за допомогою Entity Framework Core. Винесла доступ до бази в окремий інфраструктурний шар, налаштувала зв’язок один до багатьох між замовленнями та їхніми позиціями й каскадне видалення. Застосувала InitialCreate до нової бази та перевірила створення таблиць. Через Scalar створила контрольне замовлення, перевірила його наявність у SQLite й отримання за ідентифікатором. Зберегла міграції в Git, а файли бази виключила з репозиторію. Закріпила навички роботи з DbContext, конфігурацією підключення та міграціями.')

d.core_properties.author='Козікова Дар’я'
d.core_properties.title='EF Core + SQLite: міграції, зв’язок 1:N, заміна файлового сховища'
for border in list(d.styles.element.iter(qn('w:pBdr'))):
 border.getparent().remove(border)
for border in list(d.element.iter(qn('w:pBdr'))):
 border.getparent().remove(border)
d.save(out/'Звіт_Козікова_EF_Core_SQLite.docx')
print((out/'Звіт_Козікова_EF_Core_SQLite.docx').resolve())
