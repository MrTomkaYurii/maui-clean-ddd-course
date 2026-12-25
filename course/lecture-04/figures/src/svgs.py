import re,glob,sys
from PIL import ImageFont
src=open(r'%s/svg.py'%sys.argv[1],encoding='utf-8').read().split('# story')[0]
fd=glob.glob(sys.argv[2]+'/liberation-fonts-ttf-*/')[0].replace('\\','/')
exec(src.replace('/usr/share/fonts/truetype/liberation/',fd).replace("open(f'{n}.svg','w')","open(f'{n}.svg','w',encoding='utf-8')"))
RED='#B42318'
# platforms
b=BX(230,10,440,62,'Один проєкт: XAML і C#','сторінки, стилі, логіка',B)
for i,(t,a,s) in enumerate([('Android','net11.0-android','пакет .aab / .apk'),('iOS','net11.0-ios','пакет .ipa'),('macOS','net11.0-maccatalyst','застосунок .app'),('Windows','net11.0-windows…','пакет .msix або .exe')]):
    x=10+i*224
    b+=L(450,74,x+104,112)+BX(x,114,208,54,t,a)+L(x+104,170,x+104,198)+BX(x,200,208,54,'Рідні елементи','кнопка цієї системи',G)+T(x+104,278,s,z=14)
save('platforms',900,292,b)
# tree
b=BX(330,8,240,46,'Cafe.csproj','',B)
for i,(t,s,rows) in enumerate([('Що запустити','складання і старт',['MauiProgram.cs','App.xaml','AppShell.xaml','Platforms/Android','Platforms/iOS, Windows…']),('Що показати','вигляд і поведінка',['Pages/HelloPage.xaml','Pages/HelloPage.xaml.cs','Controls/DrinkCard.xaml','Menu.cs']),('Що покласти в пакет','ресурси',['Resources/AppIcon','Resources/Splash','Resources/Images','Resources/Fonts','Resources/Raw'])]):
    x=10+i*300; b+=L(450,56,x+140,82)+BX(x,84,280,52,t,s,G)
    for j,r in enumerate(rows): b+=R(x+20,144+j*34,240,28,'white')+T(x+32,163+j*34,r,'start',z=14)
save('tree',900,322,b)
# xamltree
b=T(10,22,'Розмітка','start',1)+R(10,34,470,190,G)
for i,(d,s) in enumerate([(0,'&lt;ContentPage&gt;'),(1,'&lt;VerticalStackLayout Spacing="12"&gt;'),(2,'&lt;Label Text="Капучино" FontSize="28" /&gt;'),(2,'&lt;Label x:Name="CountLabel" … /&gt;'),(2,'&lt;Button Text="Замовити" … /&gt;'),(1,'&lt;/VerticalStackLayout&gt;'),(0,'&lt;/ContentPage&gt;')]): b+=T(24+d*22,60+i*25,s,'start',z=14)
b+=L(486,128,524,128)+T(720,22,'Дерево об’єктів у пам’яті',b=1)
b+=BX(620,34,200,38,'ContentPage','',B)+L(720,74,720,92)+BX(610,94,220,38,'VerticalStackLayout','')
for i,(t,s) in enumerate([('Label','Капучино'),('Label','CountLabel'),('Button','Замовити')]): b+=L(720,134,592+i*128,170)+BX(534+i*128,172,118,52,t,s,G,14)
save('xamltree',920,236,b)
# stars
b=T(10,22,'Ширина 411, відступи Padding 16 + 16 і ColumnSpacing 8 + 8 забрали 48. Лишилося 363.','start',z=15)
b+=R(10,36,820,46,G)+T(420,64,'363 одиниці')
b+=T(10,112,'1. Auto питає дитину: напис просить 48','start',1,15)+R(10,122,108,42,'#E9B44C')+T(64,148,'48')+R(118,122,712,42,G)+T(474,148,'лишилося 315')
b+=T(10,194,'2. Решту ділять на 1 + 2 = 3 частки по 105','start',1,15)+R(10,204,108,42,'#E9B44C')+T(64,230,'Auto: 48')+R(118,204,237,42,'#CFE3EE')+T(236,230,'*: 105')+R(355,204,475,42,'#C9DDBF')+T(592,230,'2*: 210')
save('stars',840,256,b)
# boxmodel
b=R(10,10,520,250,'white')+T(24,32,'місце, яке дав батько','start',z=14)
b+=f'<rect x="60" y="50" width="420" height="180" fill="none" stroke="#1F2937" stroke-dasharray="6,4"/>'+T(270,70,'Margin: зовні елемента',z=14)
b+=R(100,84,340,112,'#E9B44C')+T(270,104,'Padding: усередині, має тло',z=14)+R(150,116,240,50,'white')+T(270,146,'вміст',b=1)
b+=T(270,216,'тло елемента сюди не заходить',z=13)
save('boxmodel',540,270,b)
# targets
b=T(150,24,'Знаки 22 × 22 упритул',b=1)+T(470,24,'Цілі 48 × 48',b=1)
for i in range(4): b+=R(62+i*44,80,40,40,'#CFE3EE')
b+='<circle cx="148" cy="100" r="46" fill="#B42318" fill-opacity=".25" stroke="#B42318"/>'+T(150,176,'палець накрив три',z=14)
for i in range(3): b+=R(330+i*100,56,88,88,'white')+R(354+i*100,80,40,40,'#CFE3EE')
b+='<circle cx="474" cy="100" r="46" fill="#B42318" fill-opacity=".25" stroke="#B42318"/>'+T(474,176,'палець накрив одну',z=14)
save('targets',660,192,b)
# virtual
b=T(140,22,'Дані: 1000 замовлень',b=1)+T(560,22,'Екран: 6 рядків',b=1)
for i in range(10):
    on=2<=i<=7
    b+=R(40,34+i*28,200,24,B if on else G)+T(140,51+i*28,f'замовлення {i+1}',z=13)
    if on: b+=L(242,46+i*28,440,64+(i-2)*34,'a')
b+=T(140,330,'…',z=16)
b+=f'<rect x="432" y="40" width="256" height="222" rx="14" fill="none" stroke="#1F2937" stroke-width="2"/>'
for i in range(6): b+=R(444,50+i*34,232,28,'white')+T(560,69+i*34,f'рядок {i+1}',z=14)
b+=L(706,250,706,58,'a',2)+T(716,140,'рядок, що','start',z=14)+T(716,158,'виїхав згори,','start',z=14)+T(716,176,'повертається','start',z=14)+T(716,194,'знизу','start',z=14)
save('virtual',840,340,b)
# listparts
b=f'<rect x="150" y="8" width="260" height="372" rx="16" fill="none" stroke="#1F2937" stroke-width="2"/>'
y=18
for t,h,f,n in [('Header',34,'white','шапка, гортається разом'),('GroupHeaderTemplate',30,'#F3E9DC','назва групи'),('ItemTemplate',40,B,'рядок за шаблоном'),('ItemTemplate',40,B,'другий рядок, той самий шаблон'),('GroupHeaderTemplate',30,'#F3E9DC','наступна група'),('ItemTemplate',40,B,'')]:
    b+=R(160,y,240,h,f)+T(280,y+h/2+5,t,z=14)+(T(424,y+h/2+5,n,'start',z=14) if n else ''); y+=h+6
b+=R(160,y,240,48,G)+T(280,y+29,'EmptyView',z=14)+T(424,y+20,'замість рядків,','start',z=14)+T(424,y+38,'коли їх немає','start',z=14); y+=54
b+=R(160,y,240,34,'white')+T(280,y+22,'Footer',z=14)+T(424,y+22,'підвал: сума','start',z=14)
b+=T(140,120,'ItemsSource','end',1,14)+T(140,138,'дані','end',z=14)
save('listparts',680,388,b)
# lookup
b=T(10,22,'Напис питає: «хто знає ключ Brand?»','start',z=15)
for i,(t,s) in enumerate([('Напис','Resources немає'),('Макет','Resources немає'),('Сторінка','Price, OldPrice; Brand немає'),('Застосунок','Brand = #6F4E37')]):
    b+=BX(10+i*216,40,190,58,t,s,B if i==3 else 'white',15)
    if i<3: b+=L(202+i*216,69,224+i*216,69)
b+=T(753,122,'знайдено, пошук спинено',z=14)
b+=T(10,160,'Якщо значень кілька, старший той, хто лівіше','start',z=15)
for i,(t,s) in enumerate([('На елементі','TextColor="…"'),('Стиль із ключем','Style="{…}"'),('Стиль без ключа','TargetType'),('За замовчуванням','від системи')]):
    b+=BX(10+i*216,174,190,54,t,s,G,15)+(T(212+i*216,206,'&gt;',b=1) if i<3 else '')
save('lookup',860,240,b)
# component
b=''
for i,(t,s,f) in enumerate([('Сторінка','DrinkCard Price="65"','white'),('Прив’язувана властивість','PriceProperty зберігає 65',B),('Прив’язка всередині','{Binding Price}','white'),('Напис','65 грн',G)]):
    b+=BX(10+i*226,14,204,62,t,s,f,15)+(L(216+i*226,45,234+i*226,45) if i<3 else '')
b+=T(338,104,'змінили значення: властивість сповіщає, напис оновлюється сам',z=14)
save('component',900,118,b)
# easing
fs=[('Linear',lambda t:t),('CubicOut',lambda t:1-(1-t)**3),('CubicInOut',lambda t:4*t**3 if t<.5 else 1-(-2*t+2)**3/2)]
b=''
for i,(n,f) in enumerate(fs):
    x=30+i*220
    b+=L(x,170,x+176,170)+L(x,170,x,24)+'<polyline fill="none" stroke="#1D4ED8" stroke-width="3" points="%s"/>'%' '.join(f'{x+t*8:.0f},{170-f(t/20)*130:.0f}' for t in range(21))
    b+=T(x+88,212,n,b=1)
    for k in range(9): b+=f'<circle cx="{x+f(k/8)*160+4:.0f}" cy="232" r="4" fill="#1D4ED8" fill-opacity=".6"/>'
    b+=T(x+176,188,'час','end',z=13)+T(x+6,20,'шлях','start',z=13)
save('easing',680,246,b)
# chain
N=[[('Проєкт','MauiProgram, App'),('Сторінка','Shell, стопка'),('Макет','сітка, стовпчик')],[('Елемент','напис, кнопка, поле'),('Список','шаблон рядка'),('Компонент','свої властивості')],[('Ресурс','колір за роллю'),('Стиль і стан','набір значень'),('Доступність','контраст, ціль, ім’я')]]
V=['містить','вміщує','']
b=''
for r,row in enumerate(N):
    for c,(t,s) in enumerate(row):
        b+=BX(10+c*320,14+r*104,220,58,t,s,B if r==1 else 'white' if r==0 else G)
        if c<2: b+=L(232+c*320,43+r*104,328+c*320,43+r*104)+T(276+c*320,36+r*104,[['показує','ділить на'],['множить','стає'],['входить у','підтримує']][r][c],z=13)
b+=L(760,74,122,116)+T(420,88,'розміщує',z=13)+L(120,220,120,178,)+T(128,204,'фарбує','start',z=13)+L(760,220,760,178)+T(768,204,'перевіряє','start',z=13)
save('chain',880,290,b)
