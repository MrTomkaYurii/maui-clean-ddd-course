import re,glob,sys
from PIL import ImageFont
src=open(r'%s/svg.py'%sys.argv[1],encoding='utf-8').read().split('# story')[0]
fd=glob.glob(sys.argv[2]+'/liberation-fonts-ttf-*/')[0].replace('\\','/')
exec(src.replace('/usr/share/fonts/truetype/liberation/',fd).replace("open(f'{n}.svg','w')","open(f'{n}.svg','w',encoding='utf-8')"))
RED='#B42318'

O="#F3E9DC"
# bindparts
b=T(430,26,'Text="{Binding CountText, Mode=OneWay}"',b=1,z=20)
for x,t,s in ((10,'Ціль','властивість елемента: Label.Text'),(232,'Шлях','ім’я у джерелі: CountText'),(454,'Режим','напрям: OneWay'),(676,'Джерело','не названо: BindingContext')): b+=BX(x,64,206,62,t,s,B if x<400 else G,13)
b+=T(430,152,'Два праві прямокутники часто не пишуть: діють типові значення',z=14)
save('bindparts',892,166,b)
# modes
b=''
for i,(m,a,s,d) in enumerate([('OneWay','>','Label.Text','показати'),('TwoWay','<>','Entry.Text','показати і прийняти'),('OneTime','1','незмінний напис','один раз'),('OneWayToSource','<','рідко','лише прийняти')]):
    y=30+i*52; b+=T(10,y+22,m,'start',1,16)+BX(150,y,170,36,'ViewModel','',B,14)+BX(480,y,170,36,'елемент','',G,14)+T(668,y+16,s,'start',z=14)+T(668,y+33,d,'start',z=13)
    if '>' in a: b+=L(326,y+(12 if '<' in a else 18),474,y+(12 if '<' in a else 18),'a',2)
    if '<' in a: b+=L(474,y+(26 if '>' in a else 18),326,y+(26 if '>' in a else 18),'a',2)
    if a=='1': b+=L(326,y+18,474,y+18,'a',2)+T(400,y+12,'раз',z=13)
save('modes',830,244,b)
# uithread
b=T(10,20,'Читаємо на потоці екрана','start',1)+T(10,60,'екран','start',z=14)
b+=R(90,36,90,36,G)+T(135,59,'кадри',z=14)+R(180,36,360,36,'#F2C4BC')+T(360,59,'читає файл: 2 с, екран стоїть',z=14)+R(540,36,90,36,G)+T(585,59,'кадри',z=14)
b+=T(300,92,'дотик',z=13)+L(300,96,300,110)+T(585,92,'відповідь на дотик',z=13)
b+=T(10,138,'Чекаємо з await','start',1)+T(10,178,'екран','start',z=14)+R(90,154,540,36,G)+T(360,177,'кадри, дотики, прокручування',z=14)
b+=T(10,226,'збоку','start',z=14)+R(180,202,360,36,B)+T(360,225,'читає файл: ті самі 2 с',z=14)+L(180,192,180,200)+L(540,200,540,192)+T(556,222,'результат','start',z=13)
save('uithread',700,250,b)
# debounce
b=T(10,22,'Людина набирає','start',1,15)
for x,s in ((150,'к'),(210,'ка'),(270,'кав'),(330,'кава')): b+='<circle cx="%d" cy="46" r="6" fill="#1F2937"/>'%x+T(x,30,s,z=14)
b+=L(140,46,800,46)+T(10,86,'Без паузи','start',1,15)
for i,x in enumerate((150,210,270,330)): b+=R(x,68+i*16,[520,300,220,150][i],13,'#F2C4BC')+T(x+[520,300,220,150][i]+6,79+i*16,['к: прийшла останньою','ка','кав','кава'][i],'start',z=12)
b+=T(10,166,'З паузою','start',1,15)
for x in (150,210,270): b+=R(x,150,54,22,'white')+L(x+6,168,x+48,154,'')
b+=R(330,150,110,22,O)+T(385,166,'300 мс тиші',z=13)+R(442,150,150,22,B)+T(517,166,'один запит',z=13)+T(600,166,'відповідь на «кава»','start',z=13)
save('debounce',900,186,b)
# stack
b=''
for i,(t,rows) in enumerate([('Список',['Список']),('new',['Список','Нова справа']),('..',['Список']),('new, потім ../todo',['Список','Справа']),('//main/list',['Список'])]):
    x=10+i*178; b+=T(x+80,22,t,b=1,z=15)
    for j,r in enumerate(rows): b+=BX(x,128-j*46,160,40,r,'',B if j==len(rows)-1 else G,14)
b+=T(440,192,'Верхній прямокутник видно на екрані, «Назад» його знімає',z=14)
save('stack',890,204,b)
# pyramid
b=''
for i,(w,t,s,c) in enumerate([(170,'Руками','вигляд, жести','#F2C4BC'),(320,'Збирання розмітки','назви у прив’язках',O),(480,'Тести ViewModel','стани, команди, тексти, маршрути',B),(640,'Тести моделі','правила',G)]):
    y=10+i*58; b+=BX(330-w/2,y,w,50,t,s,c,14)
b+=T(690,40,'повільно, рідко','start',z=14)+L(700,54,700,196,'a',2)+T(690,218,'швидко, щоразу','start',z=14)
save('pyramid',820,250,b)
# onepage
b=BX(10,40,230,200,'','',G)+T(125,30,'View (XAML)',b=1)+BX(330,40,230,200,'','',B)+T(445,30,'ViewModel (C#)',b=1)+BX(650,40,230,200,'','',O)+T(765,30,'Model',b=1)
for i,t in enumerate(['Label','Entry','Button','CollectionView']): b+=R(34,54+i*45,182,34,'white')+T(125,76+i*45,t,z=14)
for i,t in enumerate(['CountText','NewTitle','AddCommand','Items, State']): b+=R(354,54+i*45,182,34,'white')+T(445,76+i*45,t,z=14)
for i,t in enumerate(['TodoItem','ITodoStore','INavigator','IDialogs']): b+=R(674,54+i*45,182,34,'white')+T(765,76+i*45,t,z=14)
b+=L(352,71,218,71)+T(285,64,'показати',z=12)+L(352,110,218,110)+L(218,122,352,122)+T(285,103,'в обидва боки',z=12)+L(218,161,352,161)+T(285,154,'виконати',z=12)+L(352,206,218,206)+T(285,199,'сповістити',z=12)
b+=L(538,116,672,116)+T(606,109,'порти',z=12)
b+=T(445,268,'Стрілки між View і ViewModel проводить прив’язка, а не код ViewModel',z=14)
save('onepage',890,282,b)
# swap
b=BX(10,60,260,90,'SchedulePage.xaml','{Binding Sessions}, {Binding DayHeading}',B,13)
b+=BX(430,10,300,70,'SampleDay','три вигадані рядки (лекція 4)',G,13)+BX(430,128,300,70,'ScheduleViewModel','GetSchedule → справжні заняття',O,13)
b+=f'<line x1="272" y1="92" x2="426" y2="50" stroke="#8A94A0" stroke-width="2" stroke-dasharray="6,5"/>'+T(345,52,'було',z=14)+L(272,116,426,160,'a',2)+T(345,160,'стало',z=14)
save('swap',742,208,b)
