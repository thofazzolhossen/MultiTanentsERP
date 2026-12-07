ù
]C:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\HRM\Validators\HrmValidators.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
HRM  #
.# $

Validators$ .
;. /
public 
sealed 
class &
DepartmentRequestValidator .
:/ 0
AbstractValidator1 B
<B C
DepartmentRequestC T
>T U
{ 
public 
&
DepartmentRequestValidator %
(% &
)& '
{		 
RuleFor

 
(

 
x

 
=>

 
x

 
.

 
Name

 
)

 
.

 
NotEmpty

 %
(

% &
)

& '
.

' (
MaximumLength

( 5
(

5 6
$num

6 9
)

9 :
;

: ;
RuleFor 
( 
x 
=> 
x 
. 
Code 
) 
. 
NotEmpty %
(% &
)& '
.' (
MaximumLength( 5
(5 6
$num6 8
)8 9
;9 :
RuleFor 
( 
x 
=> 
x 
. 
Description "
)" #
.# $
MaximumLength$ 1
(1 2
$num2 6
)6 7
;7 8
} 
} 
public 
sealed 
class $
EmployeeRequestValidator ,
:- .
AbstractValidator/ @
<@ A
EmployeeRequestA P
>P Q
{ 
public 
$
EmployeeRequestValidator #
(# $
)$ %
{ 
RuleFor 
( 
x 
=> 
x 
. 

EmployeeNo !
)! "
." #
NotEmpty# +
(+ ,
), -
.- .
MaximumLength. ;
(; <
$num< >
)> ?
;? @
RuleFor 
( 
x 
=> 
x 
. 
	FirstName  
)  !
.! "
NotEmpty" *
(* +
)+ ,
., -
MaximumLength- :
(: ;
$num; >
)> ?
;? @
RuleFor 
( 
x 
=> 
x 
. 
LastName 
)  
.  !
NotEmpty! )
() *
)* +
.+ ,
MaximumLength, 9
(9 :
$num: =
)= >
;> ?
RuleFor 
( 
x 
=> 
x 
. 
Email 
) 
. 
NotEmpty &
(& '
)' (
.( )
EmailAddress) 5
(5 6
)6 7
.7 8
MaximumLength8 E
(E F
$numF I
)I J
;J K
RuleFor 
( 
x 
=> 
x 
. 
Designation "
)" #
.# $
MaximumLength$ 1
(1 2
$num2 5
)5 6
;6 7
RuleFor 
( 
x 
=> 
x 
. 
MonthlySalary $
)$ %
.% & 
GreaterThanOrEqualTo& :
(: ;
$num; <
)< =
.= >
When> B
(B C
xC D
=>E G
xH I
.I J
MonthlySalaryJ W
.W X
HasValueX `
)` a
;a b
RuleFor 
( 
x 
=> 
x 
. 
JoinedOn 
)  
.  !
NotEmpty! )
() *
)* +
;+ ,
} 
} ùk
]C:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\HRM\Services\EmployeeService.cs
	namespace		 	
	MultiTERP		
 
.		 
Application		 
.		  
HRM		  #
.		# $
Services		$ ,
;		, -
public 
sealed 
class 
EmployeeService #
:$ %
IEmployeeService& 6
{ 
private 
readonly !
IApplicationDbContext *
_db+ .
;. /
private 
readonly 
IDateTimeProvider &
_clock' -
;- .
public 

EmployeeService 
( !
IApplicationDbContext 0
db1 3
,3 4
IDateTimeProvider5 F
clockG L
)L M
{ 
_db 
= 
db 
; 
_clock 
= 
clock 
; 
} 
public 

async 
Task 
< 
IReadOnlyList #
<# $
EmployeeDto$ /
>/ 0
>0 1
GetAllAsync2 =
(= >
CancellationToken> O
cancellationTokenP a
=b c
defaultd k
)k l
{ 
var 
rows 
= 
await 
( 
from 
employee 
in 
_db  
.  !
	Employees! *
.* +
AsNoTracking+ 7
(7 8
)8 9
join 

department 
in 
_db "
." #
Departments# .
.. /
AsNoTracking/ ;
(; <
)< =
on 
employee 
. 
DepartmentId (
equals) /

department0 :
.: ;
Id; =
into> B
departmentsC N
from 

department 
in 
departments *
.* +
DefaultIfEmpty+ 9
(9 :
): ;
orderby 
employee 
. 
	FirstName &
,& '
employee( 0
.0 1
LastName1 9
select 
new 
{ 
Employee !
=" #
employee$ ,
,, -
DepartmentName. <
== >

department? I
==J L
nullM Q
?R S
nullT X
:Y Z

department[ e
.e f
Namef j
}k l
) 	
.	 

ToListAsync
 
( 
cancellationToken '
)' (
;( )
return!! 
rows!! 
.!! 
Select!! 
(!! 
r!! 
=>!! 
r!!  !
.!!! "
Employee!!" *
.!!* +
ToDto!!+ 0
(!!0 1
r!!1 2
.!!2 3
DepartmentName!!3 A
)!!A B
)!!B C
.!!C D
ToList!!D J
(!!J K
)!!K L
;!!L M
}"" 
public$$ 

async$$ 
Task$$ 
<$$ 
EmployeeDto$$ !
?$$! "
>$$" #
GetAsync$$$ ,
($$, -
Guid$$- 1
id$$2 4
,$$4 5
CancellationToken$$6 G
cancellationToken$$H Y
=$$Z [
default$$\ c
)$$c d
{%% 
var&& 
row&& 
=&& 
await&& 
(&& 
from'' 
employee'' 
in'' 
_db''  
.''  !
	Employees''! *
.''* +
AsNoTracking''+ 7
(''7 8
)''8 9
join(( 

department(( 
in(( 
_db(( "
.((" #
Departments((# .
.((. /
AsNoTracking((/ ;
(((; <
)((< =
on)) 
employee)) 
.)) 
DepartmentId)) (
equals))) /

department))0 :
.)): ;
Id)); =
into))> B
departments))C N
from** 

department** 
in** 
departments** *
.*** +
DefaultIfEmpty**+ 9
(**9 :
)**: ;
where++ 
employee++ 
.++ 
Id++ 
==++  
id++! #
select,, 
new,, 
{,, 
Employee,, !
=,," #
employee,,$ ,
,,,, -
DepartmentName,,. <
=,,= >

department,,? I
==,,J L
null,,M Q
?,,R S
null,,T X
:,,Y Z

department,,[ e
.,,e f
Name,,f j
},,k l
)-- 	
.--	 

FirstOrDefaultAsync--
 
(-- 
cancellationToken-- /
)--/ 0
;--0 1
return// 
row// 
?// 
.// 
Employee// 
.// 
ToDto// "
(//" #
row//# &
.//& '
DepartmentName//' 5
)//5 6
;//6 7
}00 
public22 

async22 
Task22 
<22 
EmployeeDto22 !
>22! "
CreateAsync22# .
(22. /
EmployeeRequest22/ >
request22? F
,22F G
CancellationToken22H Y
cancellationToken22Z k
=22l m
default22n u
)22u v
{33 
var44 

employeeNo44 
=44 
request44  
.44  !

EmployeeNo44! +
.44+ ,
Trim44, 0
(440 1
)441 2
;442 3
var55 
	duplicate55 
=55 
await55 
_db55 !
.55! "
	Employees55" +
.55+ ,
AnyAsync55, 4
(554 5
e555 6
=>557 9
e55: ;
.55; <

EmployeeNo55< F
==55G I

employeeNo55J T
,55T U
cancellationToken55V g
)55g h
;55h i
if66 

(66 
	duplicate66 
)66 
{77 	
throw88 
new88 "
ValidationAppException88 ,
(88, -
$"88- /
$str88/ @
{88@ A

employeeNo88A K
}88K L
$str88L ]
"88] ^
)88^ _
;88_ `
}99 	
await;; '
EnsureDepartmentExistsAsync;; )
(;;) *
request;;* 1
.;;1 2
DepartmentId;;2 >
,;;> ?
cancellationToken;;@ Q
);;Q R
;;;R S
var== 
employee== 
=== 
new== 
Employee== #
(==# $
)==$ %
;==% &
employee>> 
.>> 
Apply>> 
(>> 
request>> 
)>> 
;>>  
_db@@ 
.@@ 
	Employees@@ 
.@@ 
Add@@ 
(@@ 
employee@@ "
)@@" #
;@@# $
awaitAA 
_dbAA 
.AA 
SaveChangesAsyncAA "
(AA" #
cancellationTokenAA# 4
)AA4 5
;AA5 6
varCC 
departmentNameCC 
=CC 
awaitCC ""
GetDepartmentNameAsyncCC# 9
(CC9 :
employeeCC: B
.CCB C
DepartmentIdCCC O
,CCO P
cancellationTokenCCQ b
)CCb c
;CCc d
returnDD 
employeeDD 
.DD 
ToDtoDD 
(DD 
departmentNameDD ,
)DD, -
;DD- .
}EE 
publicGG 

asyncGG 
TaskGG 
UpdateAsyncGG !
(GG! "
GuidGG" &
idGG' )
,GG) *
EmployeeRequestGG+ :
requestGG; B
,GGB C
CancellationTokenGGD U
cancellationTokenGGV g
=GGh i
defaultGGj q
)GGq r
{HH 
varII 
employeeII 
=II 
awaitII 
_dbII  
.II  !
	EmployeesII! *
.II* +
FirstOrDefaultAsyncII+ >
(II> ?
eII? @
=>IIA C
eIID E
.IIE F
IdIIF H
==III K
idIIL N
,IIN O
cancellationTokenIIP a
)IIa b
??JJ 
throwJJ 
newJJ 
NotFoundExceptionJJ *
(JJ* +
nameofJJ+ 1
(JJ1 2
EmployeeJJ2 :
)JJ: ;
,JJ; <
idJJ= ?
)JJ? @
;JJ@ A
varLL 

employeeNoLL 
=LL 
requestLL  
.LL  !

EmployeeNoLL! +
.LL+ ,
TrimLL, 0
(LL0 1
)LL1 2
;LL2 3
varMM 
	duplicateMM 
=MM 
awaitMM 
_dbMM !
.MM! "
	EmployeesMM" +
.NN 
AnyAsyncNN 
(NN 
eNN 
=>NN 
eNN 
.NN 

EmployeeNoNN '
==NN( *

employeeNoNN+ 5
&&NN6 8
eNN9 :
.NN: ;
IdNN; =
!=NN> @
idNNA C
,NNC D
cancellationTokenNNE V
)NNV W
;NNW X
ifOO 

(OO 
	duplicateOO 
)OO 
{PP 	
throwQQ 
newQQ "
ValidationAppExceptionQQ ,
(QQ, -
$"QQ- /
$strQQ/ @
{QQ@ A

employeeNoQQA K
}QQK L
$strQQL ]
"QQ] ^
)QQ^ _
;QQ_ `
}RR 	
awaitTT '
EnsureDepartmentExistsAsyncTT )
(TT) *
requestTT* 1
.TT1 2
DepartmentIdTT2 >
,TT> ?
cancellationTokenTT@ Q
)TTQ R
;TTR S
employeeVV 
.VV 
ApplyVV 
(VV 
requestVV 
)VV 
;VV  
awaitWW 
_dbWW 
.WW 
SaveChangesAsyncWW "
(WW" #
cancellationTokenWW# 4
)WW4 5
;WW5 6
}XX 
publicZZ 

asyncZZ 
TaskZZ 
DeleteAsyncZZ !
(ZZ! "
GuidZZ" &
idZZ' )
,ZZ) *
CancellationTokenZZ+ <
cancellationTokenZZ= N
=ZZO P
defaultZZQ X
)ZZX Y
{[[ 
var\\ 
employee\\ 
=\\ 
await\\ 
_db\\  
.\\  !
	Employees\\! *
.\\* +
FirstOrDefaultAsync\\+ >
(\\> ?
e\\? @
=>\\A C
e\\D E
.\\E F
Id\\F H
==\\I K
id\\L N
,\\N O
cancellationToken\\P a
)\\a b
??]] 
throw]] 
new]] 
NotFoundException]] *
(]]* +
nameof]]+ 1
(]]1 2
Employee]]2 :
)]]: ;
,]]; <
id]]= ?
)]]? @
;]]@ A
employee__ 
.__ 
	IsDeleted__ 
=__ 
true__ !
;__! "
employee`` 
.`` 
DeletedAtUtc`` 
=`` 
_clock``  &
.``& '
UtcNow``' -
;``- .
employeeaa 
.aa 
IsActiveaa 
=aa 
falseaa !
;aa! "
awaitbb 
_dbbb 
.bb 
SaveChangesAsyncbb "
(bb" #
cancellationTokenbb# 4
)bb4 5
;bb5 6
}cc 
privateee 
asyncee 
Taskee '
EnsureDepartmentExistsAsyncee 2
(ee2 3
Guidee3 7
?ee7 8
departmentIdee9 E
,eeE F
CancellationTokeneeG X
cancellationTokeneeY j
)eej k
{ff 
ifgg 

(gg 
departmentIdgg 
isgg 
nullgg  
)gg  !
{hh 	
returnii 
;ii 
}jj 	
varll 
existsll 
=ll 
awaitll 
_dbll 
.ll 
Departmentsll *
.ll* +
AnyAsyncll+ 3
(ll3 4
dll4 5
=>ll6 8
dll9 :
.ll: ;
Idll; =
==ll> @
departmentIdllA M
,llM N
cancellationTokenllO `
)ll` a
;lla b
ifmm 

(mm 
!mm 
existsmm 
)mm 
{nn 	
throwoo 
newoo "
ValidationAppExceptionoo ,
(oo, -
$stroo- _
)oo_ `
;oo` a
}pp 	
}qq 
privatess 
asyncss 
Taskss 
<ss 
stringss 
?ss 
>ss "
GetDepartmentNameAsyncss  6
(ss6 7
Guidss7 ;
?ss; <
departmentIdss= I
,ssI J
CancellationTokenssK \
cancellationTokenss] n
)ssn o
{tt 
ifuu 

(uu 
departmentIduu 
isuu 
nulluu  
)uu  !
{vv 	
returnww 
nullww 
;ww 
}xx 	
returnzz 
awaitzz 
_dbzz 
.zz 
Departmentszz $
.{{ 
AsNoTracking{{ 
({{ 
){{ 
.|| 
Where|| 
(|| 
d|| 
=>|| 
d|| 
.|| 
Id|| 
==|| 
departmentId||  ,
)||, -
.}} 
Select}} 
(}} 
d}} 
=>}} 
d}} 
.}} 
Name}} 
)}}  
.~~ 
FirstOrDefaultAsync~~  
(~~  !
cancellationToken~~! 2
)~~2 3
;~~3 4
} 
}ÄÄ ûX
_C:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\HRM\Services\DepartmentService.cs
	namespace		 	
	MultiTERP		
 
.		 
Application		 
.		  
HRM		  #
.		# $
Services		$ ,
;		, -
public 
sealed 
class 
DepartmentService %
:& '
IDepartmentService( :
{ 
private 
readonly !
IApplicationDbContext *
_db+ .
;. /
private 
readonly 
IDateTimeProvider &
_clock' -
;- .
public 

DepartmentService 
( !
IApplicationDbContext 2
db3 5
,5 6
IDateTimeProvider7 H
clockI N
)N O
{ 
_db 
= 
db 
; 
_clock 
= 
clock 
; 
} 
public 

async 
Task 
< 
IReadOnlyList #
<# $
DepartmentDto$ 1
>1 2
>2 3
GetAllAsync4 ?
(? @
CancellationToken@ Q
cancellationTokenR c
=d e
defaultf m
)m n
{ 
var 
departments 
= 
await 
_db  #
.# $
Departments$ /
. 
AsNoTracking 
( 
) 
. 
OrderBy 
( 
d 
=> 
d 
. 
Name  
)  !
. 
ToListAsync 
( 
cancellationToken *
)* +
;+ ,
var 
counts 
= 
await 
_db 
. 
	Employees (
. 
AsNoTracking 
( 
) 
. 
Where 
( 
e 
=> 
e 
. 
DepartmentId &
!=' )
null* .
). /
.   
GroupBy   
(   
e   
=>   
e   
.   
DepartmentId   (
!  ( )
.  ) *
Value  * /
)  / 0
.!! 
Select!! 
(!! 
g!! 
=>!! 
new!! 
{!! 
DepartmentId!! +
=!!, -
g!!. /
.!!/ 0
Key!!0 3
,!!3 4
Count!!5 :
=!!; <
g!!= >
.!!> ?
Count!!? D
(!!D E
)!!E F
}!!G H
)!!H I
."" 
ToDictionaryAsync"" 
("" 
x""  
=>""! #
x""$ %
.""% &
DepartmentId""& 2
,""2 3
x""4 5
=>""6 8
x""9 :
."": ;
Count""; @
,""@ A
cancellationToken""B S
)""S T
;""T U
return$$ 
departments$$ 
.%% 
Select%% 
(%% 
d%% 
=>%% 
d%% 
.%% 
ToDto%%  
(%%  !
counts%%! '
.%%' (
GetValueOrDefault%%( 9
(%%9 :
d%%: ;
.%%; <
Id%%< >
)%%> ?
)%%? @
)%%@ A
.&& 
ToList&& 
(&& 
)&& 
;&& 
}'' 
public)) 

async)) 
Task)) 
<)) 
DepartmentDto)) #
?))# $
>))$ %
GetAsync))& .
()). /
Guid))/ 3
id))4 6
,))6 7
CancellationToken))8 I
cancellationToken))J [
=))\ ]
default))^ e
)))e f
{** 
var++ 

department++ 
=++ 
await++ 
_db++ "
.++" #
Departments++# .
.,, 
AsNoTracking,, 
(,, 
),, 
.-- 
FirstOrDefaultAsync--  
(--  !
d--! "
=>--# %
d--& '
.--' (
Id--( *
==--+ -
id--. 0
,--0 1
cancellationToken--2 C
)--C D
;--D E
if// 

(// 

department// 
is// 
null// 
)// 
{00 	
return11 
null11 
;11 
}22 	
var44 
count44 
=44 
await44 
_db44 
.44 
	Employees44 '
.44' (

CountAsync44( 2
(442 3
e443 4
=>445 7
e448 9
.449 :
DepartmentId44: F
==44G I
id44J L
,44L M
cancellationToken44N _
)44_ `
;44` a
return55 

department55 
.55 
ToDto55 
(55  
count55  %
)55% &
;55& '
}66 
public88 

async88 
Task88 
<88 
DepartmentDto88 #
>88# $
CreateAsync88% 0
(880 1
DepartmentRequest881 B
request88C J
,88J K
CancellationToken88L ]
cancellationToken88^ o
=88p q
default88r y
)88y z
{99 
var:: 
code:: 
=:: 
request:: 
.:: 
Code:: 
.::  
Trim::  $
(::$ %
)::% &
.::& '
ToUpperInvariant::' 7
(::7 8
)::8 9
;::9 :
var;; 
	duplicate;; 
=;; 
await;; 
_db;; !
.;;! "
Departments;;" -
.;;- .
AnyAsync;;. 6
(;;6 7
d;;7 8
=>;;9 ;
d;;< =
.;;= >
Code;;> B
==;;C E
code;;F J
,;;J K
cancellationToken;;L ]
);;] ^
;;;^ _
if<< 

(<< 
	duplicate<< 
)<< 
{== 	
throw>> 
new>> "
ValidationAppException>> ,
(>>, -
$">>- /
$str>>/ @
{>>@ A
code>>A E
}>>E F
$str>>F W
">>W X
)>>X Y
;>>Y Z
}?? 	
varAA 

departmentAA 
=AA 
newAA 

DepartmentAA '
(AA' (
)AA( )
;AA) *

departmentBB 
.BB 
ApplyBB 
(BB 
requestBB  
)BB  !
;BB! "
_dbDD 
.DD 
DepartmentsDD 
.DD 
AddDD 
(DD 

departmentDD &
)DD& '
;DD' (
awaitEE 
_dbEE 
.EE 
SaveChangesAsyncEE "
(EE" #
cancellationTokenEE# 4
)EE4 5
;EE5 6
returnGG 

departmentGG 
.GG 
ToDtoGG 
(GG  
$numGG  !
)GG! "
;GG" #
}HH 
publicJJ 

asyncJJ 
TaskJJ 
UpdateAsyncJJ !
(JJ! "
GuidJJ" &
idJJ' )
,JJ) *
DepartmentRequestJJ+ <
requestJJ= D
,JJD E
CancellationTokenJJF W
cancellationTokenJJX i
=JJj k
defaultJJl s
)JJs t
{KK 
varLL 

departmentLL 
=LL 
awaitLL 
_dbLL "
.LL" #
DepartmentsLL# .
.LL. /
FirstOrDefaultAsyncLL/ B
(LLB C
dLLC D
=>LLE G
dLLH I
.LLI J
IdLLJ L
==LLM O
idLLP R
,LLR S
cancellationTokenLLT e
)LLe f
??MM 
throwMM 
newMM 
NotFoundExceptionMM *
(MM* +
nameofMM+ 1
(MM1 2

DepartmentMM2 <
)MM< =
,MM= >
idMM? A
)MMA B
;MMB C
varOO 
codeOO 
=OO 
requestOO 
.OO 
CodeOO 
.OO  
TrimOO  $
(OO$ %
)OO% &
.OO& '
ToUpperInvariantOO' 7
(OO7 8
)OO8 9
;OO9 :
varPP 
	duplicatePP 
=PP 
awaitPP 
_dbPP !
.PP! "
DepartmentsPP" -
.QQ 
AnyAsyncQQ 
(QQ 
dQQ 
=>QQ 
dQQ 
.QQ 
CodeQQ !
==QQ" $
codeQQ% )
&&QQ* ,
dQQ- .
.QQ. /
IdQQ/ 1
!=QQ2 4
idQQ5 7
,QQ7 8
cancellationTokenQQ9 J
)QQJ K
;QQK L
ifRR 

(RR 
	duplicateRR 
)RR 
{SS 	
throwTT 
newTT "
ValidationAppExceptionTT ,
(TT, -
$"TT- /
$strTT/ @
{TT@ A
codeTTA E
}TTE F
$strTTF W
"TTW X
)TTX Y
;TTY Z
}UU 	

departmentWW 
.WW 
ApplyWW 
(WW 
requestWW  
)WW  !
;WW! "
awaitXX 
_dbXX 
.XX 
SaveChangesAsyncXX "
(XX" #
cancellationTokenXX# 4
)XX4 5
;XX5 6
}YY 
public[[ 

async[[ 
Task[[ 
DeleteAsync[[ !
([[! "
Guid[[" &
id[[' )
,[[) *
CancellationToken[[+ <
cancellationToken[[= N
=[[O P
default[[Q X
)[[X Y
{\\ 
var]] 

department]] 
=]] 
await]] 
_db]] "
.]]" #
Departments]]# .
.]]. /
FirstOrDefaultAsync]]/ B
(]]B C
d]]C D
=>]]E G
d]]H I
.]]I J
Id]]J L
==]]M O
id]]P R
,]]R S
cancellationToken]]T e
)]]e f
??^^ 
throw^^ 
new^^ 
NotFoundException^^ *
(^^* +
nameof^^+ 1
(^^1 2

Department^^2 <
)^^< =
,^^= >
id^^? A
)^^A B
;^^B C
var`` 
hasEmployees`` 
=`` 
await``  
_db``! $
.``$ %
	Employees``% .
.``. /
AnyAsync``/ 7
(``7 8
e``8 9
=>``: <
e``= >
.``> ?
DepartmentId``? K
==``L N
id``O Q
,``Q R
cancellationToken``S d
)``d e
;``e f
ifaa 

(aa 
hasEmployeesaa 
)aa 
{bb 	
throwcc 
newcc "
ValidationAppExceptioncc ,
(cc, -
$strcc- m
)ccm n
;ccn o
}dd 	

departmentff 
.ff 
	IsDeletedff 
=ff 
trueff #
;ff# $

departmentgg 
.gg 
DeletedAtUtcgg 
=gg  !
_clockgg" (
.gg( )
UtcNowgg) /
;gg/ 0
awaithh 
_dbhh 
.hh 
SaveChangesAsynchh "
(hh" #
cancellationTokenhh# 4
)hh4 5
;hh5 6
}ii 
}jj –'
YC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\HRM\Mappings\HrmMappings.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
HRM  #
.# $
Mappings$ ,
;, -
public 
static 
class 
HrmMappings 
{ 
public 

static 
DepartmentDto 
ToDto  %
(% &
this& *

Department+ 5

department6 @
,@ A
intB E
employeeCountF S
)S T
=>U W
new		 
(		 

department		 
.		 
Id		 
,		 

department		 %
.		% &
Name		& *
,		* +

department		, 6
.		6 7
Code		7 ;
,		; <

department		= G
.		G H
Description		H S
,		S T
employeeCount		U b
)		b c
;		c d
public 

static 
EmployeeDto 
ToDto #
(# $
this$ (
Employee) 1
employee2 :
,: ;
string< B
?B C
departmentNameD R
)R S
=>T V
new 
( 
employee 
. 
Id 
, 
employee !
.! "

EmployeeNo" ,
,, -
employee. 6
.6 7
	FirstName7 @
,@ A
employeeB J
.J K
LastNameK S
,S T
employee 
. 
Email 
, 
employee $
.$ %
Designation% 0
,0 1
employee2 :
.: ;
DepartmentId; G
,G H
departmentNameI W
,W X
employee 
. 
JoinedOn 
, 
employee '
.' (
MonthlySalary( 5
,5 6
employee7 ?
.? @
IsActive@ H
)H I
;I J
public 

static 
void 
Apply 
( 
this !

Department" ,

department- 7
,7 8
DepartmentRequest9 J
requestK R
)R S
{ 

department 
. 
Name 
= 
request !
.! "
Name" &
.& '
Trim' +
(+ ,
), -
;- .

department 
. 
Code 
= 
request !
.! "
Code" &
.& '
Trim' +
(+ ,
), -
.- .
ToUpperInvariant. >
(> ?
)? @
;@ A

department 
. 
Description 
=  
request! (
.( )
Description) 4
?4 5
.5 6
Trim6 :
(: ;
); <
;< =
} 
public 

static 
void 
Apply 
( 
this !
Employee" *
employee+ 3
,3 4
EmployeeRequest5 D
requestE L
)L M
{ 
employee 
. 

EmployeeNo 
= 
request %
.% &

EmployeeNo& 0
.0 1
Trim1 5
(5 6
)6 7
;7 8
employee 
. 
	FirstName 
= 
request $
.$ %
	FirstName% .
.. /
Trim/ 3
(3 4
)4 5
;5 6
employee 
. 
LastName 
= 
request #
.# $
LastName$ ,
., -
Trim- 1
(1 2
)2 3
;3 4
employee 
. 
Email 
= 
request  
.  !
Email! &
.& '
Trim' +
(+ ,
), -
;- .
employee 
. 
Designation 
= 
request &
.& '
Designation' 2
?2 3
.3 4
Trim4 8
(8 9
)9 :
;: ;
employee 
. 
DepartmentId 
= 
request  '
.' (
DepartmentId( 4
;4 5
employee 
. 
JoinedOn 
= 
request #
.# $
JoinedOn$ ,
., -
Date- 1
;1 2
employee   
.   
MonthlySalary   
=    
request  ! (
.  ( )
MonthlySalary  ) 6
;  6 7
employee!! 
.!! 
IsActive!! 
=!! 
request!! #
.!!# $
IsActive!!$ ,
;!!, -
}"" 
}## ô
]C:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\HRM\Interfaces\HrmInterfaces.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
HRM  #
.# $

Interfaces$ .
;. /
public 
	interface 
IDepartmentService #
{ 
Task 
< 	
IReadOnlyList	 
< 
DepartmentDto $
>$ %
>% &
GetAllAsync' 2
(2 3
CancellationToken3 D
cancellationTokenE V
=W X
defaultY `
)` a
;a b
Task 
< 	
DepartmentDto	 
? 
> 
GetAsync !
(! "
Guid" &
id' )
,) *
CancellationToken+ <
cancellationToken= N
=O P
defaultQ X
)X Y
;Y Z
Task		 
<		 	
DepartmentDto			 
>		 
CreateAsync		 #
(		# $
DepartmentRequest		$ 5
request		6 =
,		= >
CancellationToken		? P
cancellationToken		Q b
=		c d
default		e l
)		l m
;		m n
Task

 
UpdateAsync

	 
(

 
Guid

 
id

 
,

 
DepartmentRequest

 /
request

0 7
,

7 8
CancellationToken

9 J
cancellationToken

K \
=

] ^
default

_ f
)

f g
;

g h
Task 
DeleteAsync	 
( 
Guid 
id 
, 
CancellationToken /
cancellationToken0 A
=B C
defaultD K
)K L
;L M
} 
public 
	interface 
IEmployeeService !
{ 
Task 
< 	
IReadOnlyList	 
< 
EmployeeDto "
>" #
># $
GetAllAsync% 0
(0 1
CancellationToken1 B
cancellationTokenC T
=U V
defaultW ^
)^ _
;_ `
Task 
< 	
EmployeeDto	 
? 
> 
GetAsync 
(  
Guid  $
id% '
,' (
CancellationToken) :
cancellationToken; L
=M N
defaultO V
)V W
;W X
Task 
< 	
EmployeeDto	 
> 
CreateAsync !
(! "
EmployeeRequest" 1
request2 9
,9 :
CancellationToken; L
cancellationTokenM ^
=_ `
defaulta h
)h i
;i j
Task 
UpdateAsync	 
( 
Guid 
id 
, 
EmployeeRequest -
request. 5
,5 6
CancellationToken7 H
cancellationTokenI Z
=[ \
default] d
)d e
;e f
Task 
DeleteAsync	 
( 
Guid 
id 
, 
CancellationToken /
cancellationToken0 A
=B C
defaultD K
)K L
;L M
} »!
QC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\HRM\DTOs\HrmDtos.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
HRM  #
.# $
DTOs$ (
;( )
public 
sealed 
record 
DepartmentDto "
(" #
Guid 
Id	 
, 
string 

Name 
, 
string 

Code 
, 
string 

?
 
Description 
, 
int 
EmployeeCount 
) 
; 
public

 
sealed

 
class

 
DepartmentRequest

 %
{ 
public 

string 
Name 
{ 
get 
; 
set !
;! "
}# $
=% &
string' -
.- .
Empty. 3
;3 4
public 

string 
Code 
{ 
get 
; 
set !
;! "
}# $
=% &
string' -
.- .
Empty. 3
;3 4
public 

string 
? 
Description 
{  
get! $
;$ %
set& )
;) *
}+ ,
} 
public 
sealed 
record 
EmployeeDto  
(  !
Guid 
Id	 
, 
string 


EmployeeNo 
, 
string 

	FirstName 
, 
string 

LastName 
, 
string 

Email 
, 
string 

?
 
Designation 
, 
Guid 
? 	
DepartmentId
 
, 
string 

?
 
DepartmentName 
, 
DateTime 
JoinedOn 
, 
decimal 
? 
MonthlySalary 
, 
bool 
IsActive	 
) 
; 
public 
sealed 
class 
EmployeeRequest #
{ 
public   

string   

EmployeeNo   
{   
get   "
;  " #
set  $ '
;  ' (
}  ) *
=  + ,
string  - 3
.  3 4
Empty  4 9
;  9 :
public!! 

string!! 
	FirstName!! 
{!! 
get!! !
;!!! "
set!!# &
;!!& '
}!!( )
=!!* +
string!!, 2
.!!2 3
Empty!!3 8
;!!8 9
public"" 

string"" 
LastName"" 
{"" 
get""  
;""  !
set""" %
;""% &
}""' (
="") *
string""+ 1
.""1 2
Empty""2 7
;""7 8
public## 

string## 
Email## 
{## 
get## 
;## 
set## "
;##" #
}##$ %
=##& '
string##( .
.##. /
Empty##/ 4
;##4 5
public$$ 

string$$ 
?$$ 
Designation$$ 
{$$  
get$$! $
;$$$ %
set$$& )
;$$) *
}$$+ ,
public%% 

Guid%% 
?%% 
DepartmentId%% 
{%% 
get%%  #
;%%# $
set%%% (
;%%( )
}%%* +
public&& 

DateTime&& 
JoinedOn&& 
{&& 
get&& "
;&&" #
set&&$ '
;&&' (
}&&) *
=&&+ ,
DateTime&&- 5
.&&5 6
UtcNow&&6 <
.&&< =
Date&&= A
;&&A B
public'' 

decimal'' 
?'' 
MonthlySalary'' !
{''" #
get''$ '
;''' (
set'') ,
;'', -
}''. /
public(( 

bool(( 
IsActive(( 
{(( 
get(( 
;(( 
set((  #
;((# $
}((% &
=((' (
true(() -
;((- .
})) ∞
TC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\DependencyInjection.cs
	namespace 	
	MultiTERP
 
. 
Application 
;  
public 
static 
class 
DependencyInjection '
{ 
public 

static 
IServiceCollection $
AddApplication% 3
(3 4
this4 8
IServiceCollection9 K
servicesL T
)T U
{ 
services 
. %
AddValidatorsFromAssembly *
(* +
typeof+ 1
(1 2
DependencyInjection2 E
)E F
.F G
AssemblyG O
)O P
;P Q
services 
. 

AddMediatR 
( 
configuration )
=>* ,
{ 	
configuration 
. (
RegisterServicesFromAssembly 6
(6 7
typeof7 =
(= >
DependencyInjection> Q
)Q R
.R S
AssemblyS [
)[ \
;\ ]
configuration 
. 
AddOpenBehavior )
() *
typeof* 0
(0 1
ValidationBehavior1 C
<C D
,D E
>E F
)F G
)G H
;H I
} 	
)	 

;
 
services 
. 
	AddScoped 
< 
IPermissionService -
,- .
PermissionService/ @
>@ A
(A B
)B C
;C D
services 
. 
	AddScoped 
< $
ITenantManagementService 3
,3 4#
TenantManagementService5 L
>L M
(M N
)N O
;O P
services 
. 
	AddScoped 
< "
IUserManagementService 1
,1 2!
UserManagementService3 H
>H I
(I J
)J K
;K L
services 
. 
	AddScoped 
< "
IAuthenticationService 1
,1 2!
AuthenticationService3 H
>H I
(I J
)J K
;K L
services   
.   
	AddScoped   
<   
IAuditService   (
,  ( )
AuditService  * 6
>  6 7
(  7 8
)  8 9
;  9 :
services"" 
."" 
	AddScoped"" 
<"" 
ICustomerService"" +
,""+ ,
CustomerService""- <
>""< =
(""= >
)""> ?
;""? @
services## 
.## 
	AddScoped## 
<## 
ILeadService## '
,##' (
LeadService##) 4
>##4 5
(##5 6
)##6 7
;##7 8
services$$ 
.$$ 
	AddScoped$$ 
<$$ 
IOpportunityService$$ .
,$$. /
OpportunityService$$0 B
>$$B C
($$C D
)$$D E
;$$E F
services&& 
.&& 
	AddScoped&& 
<&& 
IDepartmentService&& -
,&&- .
DepartmentService&&/ @
>&&@ A
(&&A B
)&&B C
;&&C D
services'' 
.'' 
	AddScoped'' 
<'' 
IEmployeeService'' +
,''+ ,
EmployeeService''- <
>''< =
(''= >
)''> ?
;''? @
return)) 
services)) 
;)) 
}** 
}++ ˚.
]C:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\CRM\Validators\CrmValidators.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
CRM  #
.# $

Validators$ .
;. /
public 
sealed 
class $
CustomerRequestValidator ,
:- .
AbstractValidator/ @
<@ A
CustomerRequestA P
>P Q
{ 
public 
$
CustomerRequestValidator #
(# $
)$ %
{		 
RuleFor

 
(

 
x

 
=>

 
x

 
.

 
Name

 
)

 
.

 
NotEmpty

 %
(

% &
)

& '
.

' (
MaximumLength

( 5
(

5 6
$num

6 9
)

9 :
;

: ;
RuleFor 
( 
x 
=> 
x 
. 
Email 
) 
. 
EmailAddress *
(* +
)+ ,
., -
MaximumLength- :
(: ;
$num; >
)> ?
.? @
When@ D
(D E
xE F
=>G I
!J K
stringK Q
.Q R
IsNullOrWhiteSpaceR d
(d e
xe f
.f g
Emailg l
)l m
)m n
;n o
RuleFor 
( 
x 
=> 
x 
. 
Phone 
) 
. 
MaximumLength +
(+ ,
$num, .
). /
;/ 0
RuleFor 
( 
x 
=> 
x 
. 
Website 
) 
.  
MaximumLength  -
(- .
$num. 1
)1 2
;2 3
RuleFor 
( 
x 
=> 
x 
. 
Industry 
)  
.  !
MaximumLength! .
(. /
$num/ 2
)2 3
;3 4
RuleFor 
( 
x 
=> 
x 
. 
Notes 
) 
. 
MaximumLength +
(+ ,
$num, 0
)0 1
;1 2
} 
} 
public 
sealed 
class  
LeadRequestValidator (
:) *
AbstractValidator+ <
<< =
LeadRequest= H
>H I
{ 
public 
 
LeadRequestValidator 
(  
)  !
{ 
RuleFor 
( 
x 
=> 
x 
. 
CompanyName "
)" #
.# $
NotEmpty$ ,
(, -
)- .
.. /
MaximumLength/ <
(< =
$num= @
)@ A
;A B
RuleFor 
( 
x 
=> 
x 
. 
ContactName "
)" #
.# $
NotEmpty$ ,
(, -
)- .
.. /
MaximumLength/ <
(< =
$num= @
)@ A
;A B
RuleFor 
( 
x 
=> 
x 
. 
Email 
) 
. 
EmailAddress *
(* +
)+ ,
., -
MaximumLength- :
(: ;
$num; >
)> ?
.? @
When@ D
(D E
xE F
=>G I
!J K
stringK Q
.Q R
IsNullOrWhiteSpaceR d
(d e
xe f
.f g
Emailg l
)l m
)m n
;n o
RuleFor 
( 
x 
=> 
x 
. 
Phone 
) 
. 
MaximumLength +
(+ ,
$num, .
). /
;/ 0
RuleFor 
( 
x 
=> 
x 
. 
EstimatedValue %
)% &
.& ' 
GreaterThanOrEqualTo' ;
(; <
$num< =
)= >
;> ?
RuleFor 
( 
x 
=> 
x 
. 
Notes 
) 
. 
MaximumLength +
(+ ,
$num, 0
)0 1
;1 2
} 
} 
public   
sealed   
class   '
OpportunityRequestValidator   /
:  0 1
AbstractValidator  2 C
<  C D
OpportunityRequest  D V
>  V W
{!! 
public"" 
'
OpportunityRequestValidator"" &
(""& '
)""' (
{## 
RuleFor$$ 
($$ 
x$$ 
=>$$ 
x$$ 
.$$ 

CustomerId$$ !
)$$! "
.$$" #
NotEmpty$$# +
($$+ ,
)$$, -
;$$- .
RuleFor%% 
(%% 
x%% 
=>%% 
x%% 
.%% 
Name%% 
)%% 
.%% 
NotEmpty%% %
(%%% &
)%%& '
.%%' (
MaximumLength%%( 5
(%%5 6
$num%%6 9
)%%9 :
;%%: ;
RuleFor&& 
(&& 
x&& 
=>&& 
x&& 
.&& 
Amount&& 
)&& 
.&&  
GreaterThanOrEqualTo&& 3
(&&3 4
$num&&4 5
)&&5 6
;&&6 7
RuleFor'' 
('' 
x'' 
=>'' 
x'' 
.'' 
Notes'' 
)'' 
.'' 
MaximumLength'' +
(''+ ,
$num'', 0
)''0 1
;''1 2
}(( 
})) ÑJ
`C:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\CRM\Services\OpportunityService.cs
	namespace		 	
	MultiTERP		
 
.		 
Application		 
.		  
CRM		  #
.		# $
Services		$ ,
;		, -
public 
sealed 
class 
OpportunityService &
:' (
IOpportunityService) <
{ 
private 
readonly !
IApplicationDbContext *
_db+ .
;. /
private 
readonly 
IDateTimeProvider &
_clock' -
;- .
public 

OpportunityService 
( !
IApplicationDbContext 3
db4 6
,6 7
IDateTimeProvider8 I
clockJ O
)O P
{ 
_db 
= 
db 
; 
_clock 
= 
clock 
; 
} 
public 

async 
Task 
< 
IReadOnlyList #
<# $
OpportunityDto$ 2
>2 3
>3 4
GetAllAsync5 @
(@ A
CancellationTokenA R
cancellationTokenS d
=e f
defaultg n
)n o
{ 
var 
rows 
= 
await 
( 
from 
opportunity 
in 
_db  #
.# $
Opportunities$ 1
.1 2
AsNoTracking2 >
(> ?
)? @
join 
customer 
in 
_db  
.  !
	Customers! *
.* +
AsNoTracking+ 7
(7 8
)8 9
on: <
opportunity= H
.H I

CustomerIdI S
equalsT Z
customer[ c
.c d
Idd f
orderby 
opportunity 
.  
Name  $
select 
new 
{ 
Opportunity $
=% &
opportunity' 2
,2 3
CustomerName4 @
=A B
customerC K
.K L
NameL P
}Q R
) 	
.	 

ToListAsync
 
( 
cancellationToken '
)' (
;( )
return 
rows 
. 
Select 
( 
r 
=> 
r  !
.! "
Opportunity" -
.- .
ToDto. 3
(3 4
r4 5
.5 6
CustomerName6 B
)B C
)C D
.D E
ToListE K
(K L
)L M
;M N
}   
public"" 

async"" 
Task"" 
<"" 
OpportunityDto"" $
?""$ %
>""% &
GetAsync""' /
(""/ 0
Guid""0 4
id""5 7
,""7 8
CancellationToken""9 J
cancellationToken""K \
=""] ^
default""_ f
)""f g
{## 
var$$ 
row$$ 
=$$ 
await$$ 
($$ 
from%% 
opportunity%% 
in%% 
_db%%  #
.%%# $
Opportunities%%$ 1
.%%1 2
AsNoTracking%%2 >
(%%> ?
)%%? @
join&& 
customer&& 
in&& 
_db&&  
.&&  !
	Customers&&! *
.&&* +
AsNoTracking&&+ 7
(&&7 8
)&&8 9
on&&: <
opportunity&&= H
.&&H I

CustomerId&&I S
equals&&T Z
customer&&[ c
.&&c d
Id&&d f
where'' 
opportunity'' 
.'' 
Id''  
==''! #
id''$ &
select(( 
new(( 
{(( 
Opportunity(( $
=((% &
opportunity((' 2
,((2 3
CustomerName((4 @
=((A B
customer((C K
.((K L
Name((L P
}((Q R
))) 	
.))	 

FirstOrDefaultAsync))
 
()) 
cancellationToken)) /
)))/ 0
;))0 1
return++ 
row++ 
?++ 
.++ 
Opportunity++ 
.++  
ToDto++  %
(++% &
row++& )
.++) *
CustomerName++* 6
)++6 7
;++7 8
},, 
public.. 

async.. 
Task.. 
<.. 
OpportunityDto.. $
>..$ %
CreateAsync..& 1
(..1 2
OpportunityRequest..2 D
request..E L
,..L M
CancellationToken..N _
cancellationToken..` q
=..r s
default..t {
)..{ |
{// 
var00 
customer00 
=00 
await00 
_db00  
.00  !
	Customers00! *
.11 
AsNoTracking11 
(11 
)11 
.22 
FirstOrDefaultAsync22  
(22  !
c22! "
=>22# %
c22& '
.22' (
Id22( *
==22+ -
request22. 5
.225 6

CustomerId226 @
,22@ A
cancellationToken22B S
)22S T
??33 
throw33 
new33 "
ValidationAppException33 /
(33/ 0
$str330 `
)33` a
;33a b
var55 
opportunity55 
=55 
new55 
Opportunity55 )
(55) *
)55* +
;55+ ,
opportunity66 
.66 
Apply66 
(66 
request66 !
)66! "
;66" #
_db88 
.88 
Opportunities88 
.88 
Add88 
(88 
opportunity88 )
)88) *
;88* +
await99 
_db99 
.99 
SaveChangesAsync99 "
(99" #
cancellationToken99# 4
)994 5
;995 6
return;; 
opportunity;; 
.;; 
ToDto;;  
(;;  !
customer;;! )
.;;) *
Name;;* .
);;. /
;;;/ 0
}<< 
public>> 

async>> 
Task>> 
UpdateAsync>> !
(>>! "
Guid>>" &
id>>' )
,>>) *
OpportunityRequest>>+ =
request>>> E
,>>E F
CancellationToken>>G X
cancellationToken>>Y j
=>>k l
default>>m t
)>>t u
{?? 
var@@ 
opportunity@@ 
=@@ 
await@@ 
_db@@  #
.@@# $
Opportunities@@$ 1
.@@1 2
FirstOrDefaultAsync@@2 E
(@@E F
o@@F G
=>@@H J
o@@K L
.@@L M
Id@@M O
==@@P R
id@@S U
,@@U V
cancellationToken@@W h
)@@h i
??AA 
throwAA 
newAA 
NotFoundExceptionAA *
(AA* +
nameofAA+ 1
(AA1 2
OpportunityAA2 =
)AA= >
,AA> ?
idAA@ B
)AAB C
;AAC D
varCC 
customerExistsCC 
=CC 
awaitCC "
_dbCC# &
.CC& '
	CustomersCC' 0
.CC0 1
AnyAsyncCC1 9
(CC9 :
cCC: ;
=>CC< >
cCC? @
.CC@ A
IdCCA C
==CCD F
requestCCG N
.CCN O

CustomerIdCCO Y
,CCY Z
cancellationTokenCC[ l
)CCl m
;CCm n
ifDD 

(DD 
!DD 
customerExistsDD 
)DD 
{EE 	
throwFF 
newFF "
ValidationAppExceptionFF ,
(FF, -
$strFF- ]
)FF] ^
;FF^ _
}GG 	
opportunityII 
.II 
ApplyII 
(II 
requestII !
)II! "
;II" #
awaitJJ 
_dbJJ 
.JJ 
SaveChangesAsyncJJ "
(JJ" #
cancellationTokenJJ# 4
)JJ4 5
;JJ5 6
}KK 
publicMM 

asyncMM 
TaskMM 
DeleteAsyncMM !
(MM! "
GuidMM" &
idMM' )
,MM) *
CancellationTokenMM+ <
cancellationTokenMM= N
=MMO P
defaultMMQ X
)MMX Y
{NN 
varOO 
opportunityOO 
=OO 
awaitOO 
_dbOO  #
.OO# $
OpportunitiesOO$ 1
.OO1 2
FirstOrDefaultAsyncOO2 E
(OOE F
oOOF G
=>OOH J
oOOK L
.OOL M
IdOOM O
==OOP R
idOOS U
,OOU V
cancellationTokenOOW h
)OOh i
??PP 
throwPP 
newPP 
NotFoundExceptionPP *
(PP* +
nameofPP+ 1
(PP1 2
OpportunityPP2 =
)PP= >
,PP> ?
idPP@ B
)PPB C
;PPC D
opportunityRR 
.RR 
	IsDeletedRR 
=RR 
trueRR  $
;RR$ %
opportunitySS 
.SS 
DeletedAtUtcSS  
=SS! "
_clockSS# )
.SS) *
UtcNowSS* 0
;SS0 1
awaitTT 
_dbTT 
.TT 
SaveChangesAsyncTT "
(TT" #
cancellationTokenTT# 4
)TT4 5
;TT5 6
}UU 
}VV Û2
YC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\CRM\Services\LeadService.cs
	namespace		 	
	MultiTERP		
 
.		 
Application		 
.		  
CRM		  #
.		# $
Services		$ ,
;		, -
public 
sealed 
class 
LeadService 
:  !
ILeadService" .
{ 
private 
readonly !
IApplicationDbContext *
_db+ .
;. /
private 
readonly 
IDateTimeProvider &
_clock' -
;- .
public 

LeadService 
( !
IApplicationDbContext ,
db- /
,/ 0
IDateTimeProvider1 B
clockC H
)H I
{ 
_db 
= 
db 
; 
_clock 
= 
clock 
; 
} 
public 

async 
Task 
< 
IReadOnlyList #
<# $
LeadDto$ +
>+ ,
>, -
GetAllAsync. 9
(9 :
CancellationToken: K
cancellationTokenL ]
=^ _
default` g
)g h
{ 
var 
leads 
= 
await 
_db 
. 
Leads #
. 
AsNoTracking 
( 
) 
. 
OrderByDescending 
( 
l  
=>! #
l$ %
.% &
CreatedAtUtc& 2
)2 3
. 
ToListAsync 
( 
cancellationToken *
)* +
;+ ,
return 
leads 
. 
Select 
( 
l 
=>  
l! "
." #
ToDto# (
(( )
)) *
)* +
.+ ,
ToList, 2
(2 3
)3 4
;4 5
} 
public   

async   
Task   
<   
LeadDto   
?   
>   
GetAsync    (
(  ( )
Guid  ) -
id  . 0
,  0 1
CancellationToken  2 C
cancellationToken  D U
=  V W
default  X _
)  _ `
{!! 
var"" 
lead"" 
="" 
await"" 
_db"" 
."" 
Leads"" "
.## 
AsNoTracking## 
(## 
)## 
.$$ 
FirstOrDefaultAsync$$  
($$  !
l$$! "
=>$$# %
l$$& '
.$$' (
Id$$( *
==$$+ -
id$$. 0
,$$0 1
cancellationToken$$2 C
)$$C D
;$$D E
return&& 
lead&& 
?&& 
.&& 
ToDto&& 
(&& 
)&& 
;&& 
}'' 
public)) 

async)) 
Task)) 
<)) 
LeadDto)) 
>)) 
CreateAsync)) *
())* +
LeadRequest))+ 6
request))7 >
,))> ?
CancellationToken))@ Q
cancellationToken))R c
=))d e
default))f m
)))m n
{** 
var++ 
lead++ 
=++ 
new++ 
Lead++ 
(++ 
)++ 
;++ 
lead,, 
.,, 
Apply,, 
(,, 
request,, 
),, 
;,, 
_db.. 
... 
Leads.. 
... 
Add.. 
(.. 
lead.. 
).. 
;.. 
await// 
_db// 
.// 
SaveChangesAsync// "
(//" #
cancellationToken//# 4
)//4 5
;//5 6
return11 
lead11 
.11 
ToDto11 
(11 
)11 
;11 
}22 
public44 

async44 
Task44 
UpdateAsync44 !
(44! "
Guid44" &
id44' )
,44) *
LeadRequest44+ 6
request447 >
,44> ?
CancellationToken44@ Q
cancellationToken44R c
=44d e
default44f m
)44m n
{55 
var66 
lead66 
=66 
await66 
_db66 
.66 
Leads66 "
.66" #
FirstOrDefaultAsync66# 6
(666 7
l667 8
=>669 ;
l66< =
.66= >
Id66> @
==66A C
id66D F
,66F G
cancellationToken66H Y
)66Y Z
??77 
throw77 
new77 
NotFoundException77 *
(77* +
nameof77+ 1
(771 2
Lead772 6
)776 7
,777 8
id779 ;
)77; <
;77< =
lead99 
.99 
Apply99 
(99 
request99 
)99 
;99 
await:: 
_db:: 
.:: 
SaveChangesAsync:: "
(::" #
cancellationToken::# 4
)::4 5
;::5 6
};; 
public== 

async== 
Task== 
DeleteAsync== !
(==! "
Guid==" &
id==' )
,==) *
CancellationToken==+ <
cancellationToken=== N
===O P
default==Q X
)==X Y
{>> 
var?? 
lead?? 
=?? 
await?? 
_db?? 
.?? 
Leads?? "
.??" #
FirstOrDefaultAsync??# 6
(??6 7
l??7 8
=>??9 ;
l??< =
.??= >
Id??> @
==??A C
id??D F
,??F G
cancellationToken??H Y
)??Y Z
??@@ 
throw@@ 
new@@ 
NotFoundException@@ *
(@@* +
nameof@@+ 1
(@@1 2
Lead@@2 6
)@@6 7
,@@7 8
id@@9 ;
)@@; <
;@@< =
leadBB 
.BB 
	IsDeletedBB 
=BB 
trueBB 
;BB 
leadCC 
.CC 
DeletedAtUtcCC 
=CC 
_clockCC "
.CC" #
UtcNowCC# )
;CC) *
awaitDD 
_dbDD 
.DD 
SaveChangesAsyncDD "
(DD" #
cancellationTokenDD# 4
)DD4 5
;DD5 6
}EE 
}FF Ÿ3
]C:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\CRM\Services\CustomerService.cs
	namespace		 	
	MultiTERP		
 
.		 
Application		 
.		  
CRM		  #
.		# $
Services		$ ,
;		, -
public 
sealed 
class 
CustomerService #
:$ %
ICustomerService& 6
{ 
private 
readonly !
IApplicationDbContext *
_db+ .
;. /
private 
readonly 
IDateTimeProvider &
_clock' -
;- .
public 

CustomerService 
( !
IApplicationDbContext 0
db1 3
,3 4
IDateTimeProvider5 F
clockG L
)L M
{ 
_db 
= 
db 
; 
_clock 
= 
clock 
; 
} 
public 

async 
Task 
< 
IReadOnlyList #
<# $
CustomerDto$ /
>/ 0
>0 1
GetAllAsync2 =
(= >
CancellationToken> O
cancellationTokenP a
=b c
defaultd k
)k l
{ 
var 
	customers 
= 
await 
_db !
.! "
	Customers" +
. 
AsNoTracking 
( 
) 
. 
OrderBy 
( 
c 
=> 
c 
. 
Name  
)  !
. 
ToListAsync 
( 
cancellationToken *
)* +
;+ ,
return 
	customers 
. 
Select 
(  
c  !
=>" $
c% &
.& '
ToDto' ,
(, -
)- .
). /
./ 0
ToList0 6
(6 7
)7 8
;8 9
} 
public   

async   
Task   
<   
CustomerDto   !
?  ! "
>  " #
GetAsync  $ ,
(  , -
Guid  - 1
id  2 4
,  4 5
CancellationToken  6 G
cancellationToken  H Y
=  Z [
default  \ c
)  c d
{!! 
var"" 
customer"" 
="" 
await"" 
_db""  
.""  !
	Customers""! *
.## 
AsNoTracking## 
(## 
)## 
.$$ 
FirstOrDefaultAsync$$  
($$  !
c$$! "
=>$$# %
c$$& '
.$$' (
Id$$( *
==$$+ -
id$$. 0
,$$0 1
cancellationToken$$2 C
)$$C D
;$$D E
return&& 
customer&& 
?&& 
.&& 
ToDto&& 
(&& 
)&&  
;&&  !
}'' 
public)) 

async)) 
Task)) 
<)) 
CustomerDto)) !
>))! "
CreateAsync))# .
()). /
CustomerRequest))/ >
request))? F
,))F G
CancellationToken))H Y
cancellationToken))Z k
=))l m
default))n u
)))u v
{** 
var++ 
customer++ 
=++ 
new++ 
Customer++ #
(++# $
)++$ %
;++% &
customer,, 
.,, 
Apply,, 
(,, 
request,, 
),, 
;,,  
_db.. 
... 
	Customers.. 
... 
Add.. 
(.. 
customer.. "
).." #
;..# $
await// 
_db// 
.// 
SaveChangesAsync// "
(//" #
cancellationToken//# 4
)//4 5
;//5 6
return11 
customer11 
.11 
ToDto11 
(11 
)11 
;11  
}22 
public44 

async44 
Task44 
UpdateAsync44 !
(44! "
Guid44" &
id44' )
,44) *
CustomerRequest44+ :
request44; B
,44B C
CancellationToken44D U
cancellationToken44V g
=44h i
default44j q
)44q r
{55 
var66 
customer66 
=66 
await66 
_db66  
.66  !
	Customers66! *
.66* +
FirstOrDefaultAsync66+ >
(66> ?
c66? @
=>66A C
c66D E
.66E F
Id66F H
==66I K
id66L N
,66N O
cancellationToken66P a
)66a b
??77 
throw77 
new77 
NotFoundException77 *
(77* +
nameof77+ 1
(771 2
Customer772 :
)77: ;
,77; <
id77= ?
)77? @
;77@ A
customer99 
.99 
Apply99 
(99 
request99 
)99 
;99  
await:: 
_db:: 
.:: 
SaveChangesAsync:: "
(::" #
cancellationToken::# 4
)::4 5
;::5 6
};; 
public== 

async== 
Task== 
DeleteAsync== !
(==! "
Guid==" &
id==' )
,==) *
CancellationToken==+ <
cancellationToken=== N
===O P
default==Q X
)==X Y
{>> 
var?? 
customer?? 
=?? 
await?? 
_db??  
.??  !
	Customers??! *
.??* +
FirstOrDefaultAsync??+ >
(??> ?
c??? @
=>??A C
c??D E
.??E F
Id??F H
==??I K
id??L N
,??N O
cancellationToken??P a
)??a b
??@@ 
throw@@ 
new@@ 
NotFoundException@@ *
(@@* +
nameof@@+ 1
(@@1 2
Customer@@2 :
)@@: ;
,@@; <
id@@= ?
)@@? @
;@@@ A
customerBB 
.BB 
	IsDeletedBB 
=BB 
trueBB !
;BB! "
customerCC 
.CC 
DeletedAtUtcCC 
=CC 
_clockCC  &
.CC& '
UtcNowCC' -
;CC- .
awaitDD 
_dbDD 
.DD 
SaveChangesAsyncDD "
(DD" #
cancellationTokenDD# 4
)DD4 5
;DD5 6
}EE 
}FF ®<
YC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\CRM\Mappings\CrmMappings.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
CRM  #
.# $
Mappings$ ,
;, -
public 
static 
class 
CrmMappings 
{ 
public 

static 
CustomerDto 
ToDto #
(# $
this$ (
Customer) 1
customer2 :
): ;
=>< >
new		 
(		 
customer		 
.		 
Id		 
,		 
customer		 !
.		! "
Name		" &
,		& '
customer		( 0
.		0 1
Email		1 6
,		6 7
customer		8 @
.		@ A
Phone		A F
,		F G
customer		H P
.		P Q
Website		Q X
,		X Y
customer

 
.

 
Industry

 
,

 
customer

 '
.

' (
Notes

( -
,

- .
customer

/ 7
.

7 8
IsActive

8 @
,

@ A
customer

B J
.

J K
CreatedAtUtc

K W
)

W X
;

X Y
public 

static 
LeadDto 
ToDto 
(  
this  $
Lead% )
lead* .
). /
=>0 2
new 
( 
lead 
. 
Id 
, 
lead 
. 
CompanyName %
,% &
lead' +
.+ ,
ContactName, 7
,7 8
lead9 =
.= >
Email> C
,C D
leadE I
.I J
PhoneJ O
,O P
lead 
. 
Status 
, 
lead 
. 
EstimatedValue ,
,, -
lead. 2
.2 3
Notes3 8
,8 9
lead: >
.> ?
CreatedAtUtc? K
)K L
;L M
public 

static 
OpportunityDto  
ToDto! &
(& '
this' +
Opportunity, 7
opportunity8 C
,C D
stringE K
customerNameL X
)X Y
=>Z \
new 
( 
opportunity 
. 
Id 
, 
opportunity '
.' (

CustomerId( 2
,2 3
customerName4 @
,@ A
opportunityB M
.M N
NameN R
,R S
opportunity 
. 
Amount 
, 
opportunity  +
.+ ,
Stage, 1
,1 2
opportunity3 >
.> ?
ExpectedCloseDate? P
,P Q
opportunity 
. 
Notes 
, 
opportunity *
.* +
CreatedAtUtc+ 7
)7 8
;8 9
public 

static 
void 
Apply 
( 
this !
Customer" *
customer+ 3
,3 4
CustomerRequest5 D
requestE L
)L M
{ 
customer 
. 
Name 
= 
request 
.  
Name  $
.$ %
Trim% )
() *
)* +
;+ ,
customer 
. 
Email 
= 
request  
.  !
Email! &
?& '
.' (
Trim( ,
(, -
)- .
;. /
customer 
. 
Phone 
= 
request  
.  !
Phone! &
?& '
.' (
Trim( ,
(, -
)- .
;. /
customer 
. 
Website 
= 
request "
." #
Website# *
?* +
.+ ,
Trim, 0
(0 1
)1 2
;2 3
customer 
. 
Industry 
= 
request #
.# $
Industry$ ,
?, -
.- .
Trim. 2
(2 3
)3 4
;4 5
customer 
. 
Notes 
= 
request  
.  !
Notes! &
?& '
.' (
Trim( ,
(, -
)- .
;. /
customer 
. 
IsActive 
= 
request #
.# $
IsActive$ ,
;, -
} 
public   

static   
void   
Apply   
(   
this   !
Lead  " &
lead  ' +
,  + ,
LeadRequest  - 8
request  9 @
)  @ A
{!! 
lead"" 
."" 
CompanyName"" 
="" 
request"" "
.""" #
CompanyName""# .
."". /
Trim""/ 3
(""3 4
)""4 5
;""5 6
lead## 
.## 
ContactName## 
=## 
request## "
.##" #
ContactName### .
.##. /
Trim##/ 3
(##3 4
)##4 5
;##5 6
lead$$ 
.$$ 
Email$$ 
=$$ 
request$$ 
.$$ 
Email$$ "
?$$" #
.$$# $
Trim$$$ (
($$( )
)$$) *
;$$* +
lead%% 
.%% 
Phone%% 
=%% 
request%% 
.%% 
Phone%% "
?%%" #
.%%# $
Trim%%$ (
(%%( )
)%%) *
;%%* +
lead&& 
.&& 
Status&& 
=&& 
request&& 
.&& 
Status&& $
;&&$ %
lead'' 
.'' 
EstimatedValue'' 
='' 
request'' %
.''% &
EstimatedValue''& 4
;''4 5
lead(( 
.(( 
Notes(( 
=(( 
request(( 
.(( 
Notes(( "
?((" #
.((# $
Trim(($ (
(((( )
)(() *
;((* +
})) 
public++ 

static++ 
void++ 
Apply++ 
(++ 
this++ !
Opportunity++" -
opportunity++. 9
,++9 :
OpportunityRequest++; M
request++N U
)++U V
{,, 
opportunity-- 
.-- 

CustomerId-- 
=--  
request--! (
.--( )

CustomerId--) 3
;--3 4
opportunity.. 
... 
Name.. 
=.. 
request.. "
..." #
Name..# '
...' (
Trim..( ,
(.., -
)..- .
;... /
opportunity// 
.// 
Amount// 
=// 
request// $
.//$ %
Amount//% +
;//+ ,
opportunity00 
.00 
Stage00 
=00 
request00 #
.00# $
Stage00$ )
;00) *
opportunity11 
.11 
ExpectedCloseDate11 %
=11& '
request11( /
.11/ 0
ExpectedCloseDate110 A
;11A B
opportunity22 
.22 
Notes22 
=22 
request22 #
.22# $
Notes22$ )
?22) *
.22* +
Trim22+ /
(22/ 0
)220 1
;221 2
}33 
}44 â&
]C:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\CRM\Interfaces\CrmInterfaces.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
CRM  #
.# $

Interfaces$ .
;. /
public 
	interface 
ICustomerService !
{ 
Task 
< 	
IReadOnlyList	 
< 
CustomerDto "
>" #
># $
GetAllAsync% 0
(0 1
CancellationToken1 B
cancellationTokenC T
=U V
defaultW ^
)^ _
;_ `
Task 
< 	
CustomerDto	 
? 
> 
GetAsync 
(  
Guid  $
id% '
,' (
CancellationToken) :
cancellationToken; L
=M N
defaultO V
)V W
;W X
Task		 
<		 	
CustomerDto			 
>		 
CreateAsync		 !
(		! "
CustomerRequest		" 1
request		2 9
,		9 :
CancellationToken		; L
cancellationToken		M ^
=		_ `
default		a h
)		h i
;		i j
Task

 
UpdateAsync

	 
(

 
Guid

 
id

 
,

 
CustomerRequest

 -
request

. 5
,

5 6
CancellationToken

7 H
cancellationToken

I Z
=

[ \
default

] d
)

d e
;

e f
Task 
DeleteAsync	 
( 
Guid 
id 
, 
CancellationToken /
cancellationToken0 A
=B C
defaultD K
)K L
;L M
} 
public 
	interface 
ILeadService 
{ 
Task 
< 	
IReadOnlyList	 
< 
LeadDto 
> 
>  
GetAllAsync! ,
(, -
CancellationToken- >
cancellationToken? P
=Q R
defaultS Z
)Z [
;[ \
Task 
< 	
LeadDto	 
? 
> 
GetAsync 
( 
Guid  
id! #
,# $
CancellationToken% 6
cancellationToken7 H
=I J
defaultK R
)R S
;S T
Task 
< 	
LeadDto	 
> 
CreateAsync 
( 
LeadRequest )
request* 1
,1 2
CancellationToken3 D
cancellationTokenE V
=W X
defaultY `
)` a
;a b
Task 
UpdateAsync	 
( 
Guid 
id 
, 
LeadRequest )
request* 1
,1 2
CancellationToken3 D
cancellationTokenE V
=W X
defaultY `
)` a
;a b
Task 
DeleteAsync	 
( 
Guid 
id 
, 
CancellationToken /
cancellationToken0 A
=B C
defaultD K
)K L
;L M
} 
public 
	interface 
IOpportunityService $
{ 
Task 
< 	
IReadOnlyList	 
< 
OpportunityDto %
>% &
>& '
GetAllAsync( 3
(3 4
CancellationToken4 E
cancellationTokenF W
=X Y
defaultZ a
)a b
;b c
Task 
< 	
OpportunityDto	 
? 
> 
GetAsync "
(" #
Guid# '
id( *
,* +
CancellationToken, =
cancellationToken> O
=P Q
defaultR Y
)Y Z
;Z [
Task 
< 	
OpportunityDto	 
> 
CreateAsync $
($ %
OpportunityRequest% 7
request8 ?
,? @
CancellationTokenA R
cancellationTokenS d
=e f
defaultg n
)n o
;o p
Task 
UpdateAsync	 
( 
Guid 
id 
, 
OpportunityRequest 0
request1 8
,8 9
CancellationToken: K
cancellationTokenL ]
=^ _
default` g
)g h
;h i
Task 
DeleteAsync	 
( 
Guid 
id 
, 
CancellationToken /
cancellationToken0 A
=B C
defaultD K
)K L
;L M
} Ø2
QC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\CRM\DTOs\CrmDtos.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
CRM  #
.# $
DTOs$ (
;( )
public 
sealed 
record 
CustomerDto  
(  !
Guid 
Id	 
, 
string 

Name 
, 
string 

?
 
Email 
, 
string		 

?		
 
Phone		 
,		 
string

 

?


 
Website

 
,

 
string 

?
 
Industry 
, 
string 

?
 
Notes 
, 
bool 
IsActive	 
, 
DateTime 
CreatedAtUtc 
) 
; 
public 
sealed 
class 
CustomerRequest #
{ 
public 

string 
Name 
{ 
get 
; 
set !
;! "
}# $
=% &
string' -
.- .
Empty. 3
;3 4
public 

string 
? 
Email 
{ 
get 
; 
set  #
;# $
}% &
public 

string 
? 
Phone 
{ 
get 
; 
set  #
;# $
}% &
public 

string 
? 
Website 
{ 
get  
;  !
set" %
;% &
}' (
public 

string 
? 
Industry 
{ 
get !
;! "
set# &
;& '
}( )
public 

string 
? 
Notes 
{ 
get 
; 
set  #
;# $
}% &
public 

bool 
IsActive 
{ 
get 
; 
set  #
;# $
}% &
=' (
true) -
;- .
} 
public 
sealed 
record 
LeadDto 
( 
Guid 
Id	 
, 
string 

CompanyName 
, 
string 

ContactName 
, 
string 

?
 
Email 
, 
string   

?  
 
Phone   
,   

LeadStatus!! 
Status!! 
,!! 
decimal"" 
EstimatedValue"" 
,"" 
string## 

?##
 
Notes## 
,## 
DateTime$$ 
CreatedAtUtc$$ 
)$$ 
;$$ 
public&& 
sealed&& 
class&& 
LeadRequest&& 
{'' 
public(( 

string(( 
CompanyName(( 
{(( 
get((  #
;((# $
set((% (
;((( )
}((* +
=((, -
string((. 4
.((4 5
Empty((5 :
;((: ;
public)) 

string)) 
ContactName)) 
{)) 
get))  #
;))# $
set))% (
;))( )
}))* +
=)), -
string)). 4
.))4 5
Empty))5 :
;)): ;
public** 

string** 
?** 
Email** 
{** 
get** 
;** 
set**  #
;**# $
}**% &
public++ 

string++ 
?++ 
Phone++ 
{++ 
get++ 
;++ 
set++  #
;++# $
}++% &
public,, 


LeadStatus,, 
Status,, 
{,, 
get,, "
;,," #
set,,$ '
;,,' (
},,) *
=,,+ ,

LeadStatus,,- 7
.,,7 8
New,,8 ;
;,,; <
public-- 

decimal-- 
EstimatedValue-- !
{--" #
get--$ '
;--' (
set--) ,
;--, -
}--. /
public.. 

string.. 
?.. 
Notes.. 
{.. 
get.. 
;.. 
set..  #
;..# $
}..% &
}// 
public11 
sealed11 
record11 
OpportunityDto11 #
(11# $
Guid22 
Id22	 
,22 
Guid33 

CustomerId33	 
,33 
string44 

CustomerName44 
,44 
string55 

Name55 
,55 
decimal66 
Amount66 
,66 
OpportunityStage77 
Stage77 
,77 
DateTime88 
?88 
ExpectedCloseDate88 
,88  
string99 

?99
 
Notes99 
,99 
DateTime:: 
CreatedAtUtc:: 
):: 
;:: 
public<< 
sealed<< 
class<< 
OpportunityRequest<< &
{== 
public>> 

Guid>> 

CustomerId>> 
{>> 
get>>  
;>>  !
set>>" %
;>>% &
}>>' (
public?? 

string?? 
Name?? 
{?? 
get?? 
;?? 
set?? !
;??! "
}??# $
=??% &
string??' -
.??- .
Empty??. 3
;??3 4
public@@ 

decimal@@ 
Amount@@ 
{@@ 
get@@ 
;@@  
set@@! $
;@@$ %
}@@& '
publicAA 

OpportunityStageAA 
StageAA !
{AA" #
getAA$ '
;AA' (
setAA) ,
;AA, -
}AA. /
=AA0 1
OpportunityStageAA2 B
.AAB C
ProspectingAAC N
;AAN O
publicBB 

DateTimeBB 
?BB 
ExpectedCloseDateBB &
{BB' (
getBB) ,
;BB, -
setBB. 1
;BB1 2
}BB3 4
publicCC 

stringCC 
?CC 
NotesCC 
{CC 
getCC 
;CC 
setCC  #
;CC# $
}CC% &
}DD Ê
^C:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Common\Security\TenantContext.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Common  &
.& '
Security' /
;/ 0
public		 
sealed		 
class		 
TenantContext		 !
:		" #
ITenantContext		$ 2
,		2 3 
ITenantContextSetter		4 H
{

 
public 

Guid 
? 
TenantId 
{ 
get 
;  
private! (
set) ,
;, -
}. /
public 

string 
? 

TenantSlug 
{ 
get  #
;# $
private% ,
set- 0
;0 1
}2 3
public 

bool 
IsHost 
{ 
get 
; 
private %
set& )
;) *
}+ ,
public 

bool 
	HasTenant 
=> 
TenantId %
.% &
HasValue& .
;. /
public 

void 
	SetTenant 
( 
Guid 
tenantId '
,' (
string) /
?/ 0
slug1 5
)5 6
{ 
TenantId 
= 
tenantId 
; 

TenantSlug 
= 
slug 
; 
IsHost 
= 
false 
; 
} 
public 

void 
SetHost 
( 
) 
{ 
TenantId 
= 
null 
; 

TenantSlug 
= 
null 
; 
IsHost 
= 
true 
; 
} 
public 

void 
Clear 
( 
) 
{ 
TenantId   
=   
null   
;   

TenantSlug!! 
=!! 
null!! 
;!! 
IsHost"" 
="" 
false"" 
;"" 
}## 
}$$ ¬†
bC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Common\Security\PermissionService.cs
	namespace		 	
	MultiTERP		
 
.		 
Application		 
.		  
Common		  &
.		& '
Security		' /
;		/ 0
public 
sealed 
class 
PermissionService %
:& '
IPermissionService( :
{ 
private 
readonly !
IApplicationDbContext *
_db+ .
;. /
private 
readonly 

Dictionary 
<  
Guid  $
,$ %
UserAccessSnapshot& 8
>8 9
_cache: @
=A B
newC F
(F G
)G H
;H I
public 

PermissionService 
( !
IApplicationDbContext 2
db3 5
)5 6
{ 
_db 
= 
db 
; 
} 
public 

async 
Task 
< 
UserAccessSnapshot (
>( )
GetSnapshotAsync* :
(: ;
Guid; ?
userId@ F
,F G
CancellationTokenH Y
cancellationTokenZ k
=l m
defaultn u
)u v
{ 
if 

( 
_cache 
. 
TryGetValue 
( 
userId %
,% &
out' *
var+ .
cached/ 5
)5 6
)6 7
{ 	
return 
cached 
; 
}   	
var"" 
user"" 
="" 
await"" 
_db"" 
."" 
Users"" "
.## 
IgnoreQueryFilters## 
(##  
)##  !
.$$ 
AsNoTracking$$ 
($$ 
)$$ 
.%% 
FirstOrDefaultAsync%%  
(%%  !
u%%! "
=>%%# %
u%%& '
.%%' (
Id%%( *
==%%+ -
userId%%. 4
&&%%5 7
!%%8 9
u%%9 :
.%%: ;
	IsDeleted%%; D
,%%D E
cancellationToken%%F W
)%%W X
;%%X Y
if'' 

('' 
user'' 
is'' 
null'' 
||'' 
!'' 
user'' !
.''! "
IsActive''" *
)''* +
{(( 	
return)) 
_cache)) 
[)) 
userId))  
]))  !
=))" #
UserAccessSnapshot))$ 6
.))6 7
	Anonymous))7 @
;))@ A
}** 	
if,, 

(,, 
user,, 
.,, 
IsHost,, 
),, 
{-- 	
var.. 
hostModules.. 
=.. 
ModuleCatalog.. +
...+ ,
HostModules.., 7
.// 
ToDictionary// 
(// 
m// 
=>//  "
m//# $
.//$ %
Key//% (
,//( )
_//* +
=>//, .
true/// 3
,//3 4
StringComparer//5 C
.//C D
OrdinalIgnoreCase//D U
)//U V
;//V W
var00 
	hostPages00 
=00 
ModuleCatalog00 )
.00) *
HostModules00* 5
.11 

SelectMany11 
(11 
m11 
=>11  
m11! "
.11" #
Pages11# (
)11( )
.22 
ToDictionary22 
(22 
p22 
=>22  "
p22# $
.22$ %
Key22% (
,22( )
_22* +
=>22, .

CrudAction22/ 9
.229 :
Full22: >
,22> ?
StringComparer22@ N
.22N O
OrdinalIgnoreCase22O `
)22` a
;22a b
return44 
_cache44 
[44 
userId44  
]44  !
=44" #
new44$ '
UserAccessSnapshot44( :
(44: ;
isAuthenticated55 
:55  
true55! %
,55% &
isHost66 
:66 
true66 
,66 
tenantId77 
:77 
null77 
,77 

tenantSlug88 
:88 
null88  
,88  !
modules99 
:99 
hostModules99 $
,99$ %
pages:: 
::: 
	hostPages::  
)::  !
;::! "
};; 	
if== 

(== 
user== 
.== 
TenantId== 
is== 
not==  
Guid==! %
tenantId==& .
)==. /
{>> 	
return?? 
_cache?? 
[?? 
userId??  
]??  !
=??" #
new??$ '
UserAccessSnapshot??( :
(??: ;
true??; ?
,??? @
false??A F
,??F G
null??H L
,??L M
null??N R
)??R S
;??S T
}@@ 	
varBB 
tenantBB 
=BB 
awaitBB 
_dbBB 
.BB 
TenantsBB &
.CC 
IgnoreQueryFiltersCC 
(CC  
)CC  !
.DD 
AsNoTrackingDD 
(DD 
)DD 
.EE 
FirstOrDefaultAsyncEE  
(EE  !
tEE! "
=>EE# %
tEE& '
.EE' (
IdEE( *
==EE+ -
tenantIdEE. 6
&&EE7 9
!EE: ;
tEE; <
.EE< =
	IsDeletedEE= F
,EEF G
cancellationTokenEEH Y
)EEY Z
;EEZ [
ifGG 

(GG 
tenantGG 
isGG 
nullGG 
||GG 
!GG 
tenantGG %
.GG% &
IsActiveGG& .
)GG. /
{HH 	
returnII 
_cacheII 
[II 
userIdII  
]II  !
=II" #
newII$ '
UserAccessSnapshotII( :
(II: ;
trueII; ?
,II? @
falseIIA F
,IIF G
tenantIdIIH P
,IIP Q
tenantIIR X
?IIX Y
.IIY Z
SlugIIZ ^
)II^ _
;II_ `
}JJ 	
varLL 

moduleRowsLL 
=LL 
awaitLL 
_dbLL "
.LL" #
TenantModulesLL# 0
.MM 
IgnoreQueryFiltersMM 
(MM  
)MM  !
.NN 
AsNoTrackingNN 
(NN 
)NN 
.OO 
WhereOO 
(OO 
mOO 
=>OO 
mOO 
.OO 
TenantIdOO "
==OO# %
tenantIdOO& .
)OO. /
.PP 
ToListAsyncPP 
(PP 
cancellationTokenPP *
)PP* +
;PP+ ,
varRR 
pageRowsRR 
=RR 
awaitRR 
_dbRR  
.RR  !
TenantPagesRR! ,
.SS 
IgnoreQueryFiltersSS 
(SS  
)SS  !
.TT 
AsNoTrackingTT 
(TT 
)TT 
.UU 
WhereUU 
(UU 
pUU 
=>UU 
pUU 
.UU 
TenantIdUU "
==UU# %
tenantIdUU& .
)UU. /
.VV 
ToListAsyncVV 
(VV 
cancellationTokenVV *
)VV* +
;VV+ ,
varXX 
enabledModulesXX 
=XX 
newXX  

DictionaryXX! +
<XX+ ,
stringXX, 2
,XX2 3
boolXX4 8
>XX8 9
(XX9 :
StringComparerXX: H
.XXH I
OrdinalIgnoreCaseXXI Z
)XXZ [
;XX[ \
foreachYY 
(YY 
varYY 
moduleYY 
inYY 
ModuleCatalogYY ,
.YY, -
TenantModulesYY- :
)YY: ;
{ZZ 	
var[[ 
row[[ 
=[[ 

moduleRows[[  
.[[  !
FirstOrDefault[[! /
([[/ 0
m[[0 1
=>[[2 4
string\\ 
.\\ 
Equals\\ 
(\\ 
m\\ 
.\\  
	ModuleKey\\  )
,\\) *
module\\+ 1
.\\1 2
Key\\2 5
,\\5 6
StringComparison\\7 G
.\\G H
OrdinalIgnoreCase\\H Y
)\\Y Z
)\\Z [
;\\[ \
enabledModules]] 
[]] 
module]] !
.]]! "
Key]]" %
]]]% &
=]]' (
row]]) ,
?]], -
.]]- .
	IsEnabled]]. 7
??]]8 :
false]]; @
;]]@ A
}^^ 	
var`` 
enabledPages`` 
=`` 
new`` 
HashSet`` &
<``& '
string``' -
>``- .
(``. /
pageRowsaa 
.bb 
Wherebb 
(bb 
pbb 
=>bb 
pbb 
.bb 
	IsEnabledbb '
&&bb( *
enabledModulesbb+ 9
.bb9 :
TryGetValuebb: E
(bbE F
pbbF G
.bbG H
	ModuleKeybbH Q
,bbQ R
outbbS V
varbbW Z
onbb[ ]
)bb] ^
&&bb_ a
onbbb d
)bbd e
.cc 
Selectcc 
(cc 
pcc 
=>cc 
pcc 
.cc 
PageKeycc &
)cc& '
,cc' (
StringComparerdd 
.dd 
OrdinalIgnoreCasedd ,
)dd, -
;dd- .
varff 
userRoleIdsff 
=ff 
awaitff 
_dbff  #
.ff# $
	UserRolesff$ -
.gg 
IgnoreQueryFiltersgg 
(gg  
)gg  !
.hh 
AsNoTrackinghh 
(hh 
)hh 
.ii 
Whereii 
(ii 
rii 
=>ii 
rii 
.ii 
UserIdii  
==ii! #
userIdii$ *
)ii* +
.jj 
Selectjj 
(jj 
rjj 
=>jj 
rjj 
.jj 
RoleIdjj !
)jj! "
.kk 
ToListAsynckk 
(kk 
cancellationTokenkk *
)kk* +
;kk+ ,
varmm 
rolesmm 
=mm 
awaitmm 
_dbmm 
.mm 
Rolesmm #
.nn 
IgnoreQueryFiltersnn 
(nn  
)nn  !
.oo 
AsNoTrackingoo 
(oo 
)oo 
.pp 
Wherepp 
(pp 
rpp 
=>pp 
userRoleIdspp #
.pp# $
Containspp$ ,
(pp, -
rpp- .
.pp. /
Idpp/ 1
)pp1 2
&&pp3 5
!pp6 7
rpp7 8
.pp8 9
	IsDeletedpp9 B
)ppB C
.qq 
ToListAsyncqq 
(qq 
cancellationTokenqq *
)qq* +
;qq+ ,
varss 
isTenantAdminss 
=ss 
rolesss !
.ss! "
Anyss" %
(ss% &
rss& '
=>ss( *
stringtt 
.tt 
Equalstt 
(tt 
rtt 
.tt 
Namett  
,tt  !
SystemRoleNamestt" 1
.tt1 2
TenantAdmintt2 =
,tt= >
StringComparisontt? O
.ttO P
OrdinalIgnoreCasettP a
)tta b
)ttb c
;ttc d
varvv 
rolePermissionsvv 
=vv 
awaitvv #
_dbvv$ '
.vv' (
RolePermissionsvv( 7
.ww 
IgnoreQueryFiltersww 
(ww  
)ww  !
.xx 
AsNoTrackingxx 
(xx 
)xx 
.yy 
Whereyy 
(yy 
pyy 
=>yy 
userRoleIdsyy #
.yy# $
Containsyy$ ,
(yy, -
pyy- .
.yy. /
RoleIdyy/ 5
)yy5 6
)yy6 7
.zz 
ToListAsynczz 
(zz 
cancellationTokenzz *
)zz* +
;zz+ ,
var|| 
directPermissions|| 
=|| 
await||  %
_db||& )
.||) *
UserPermissions||* 9
.}} 
IgnoreQueryFilters}} 
(}}  
)}}  !
.~~ 
AsNoTracking~~ 
(~~ 
)~~ 
. 
Where 
( 
p 
=> 
p 
. 
UserId  
==! #
userId$ *
)* +
.
ÄÄ 
ToListAsync
ÄÄ 
(
ÄÄ 
cancellationToken
ÄÄ *
)
ÄÄ* +
;
ÄÄ+ ,
var
ÇÇ 
	roleFlags
ÇÇ 
=
ÇÇ 
rolePermissions
ÇÇ '
.
ÉÉ 
GroupBy
ÉÉ 
(
ÉÉ 
p
ÉÉ 
=>
ÉÉ 
p
ÉÉ 
.
ÉÉ 
PageKey
ÉÉ #
,
ÉÉ# $
StringComparer
ÉÉ% 3
.
ÉÉ3 4
OrdinalIgnoreCase
ÉÉ4 E
)
ÉÉE F
.
ÑÑ 
ToDictionary
ÑÑ 
(
ÑÑ 
g
ÖÖ 
=>
ÖÖ 
g
ÖÖ 
.
ÖÖ 
Key
ÖÖ 
,
ÖÖ 
g
ÜÜ 
=>
ÜÜ 
g
ÜÜ 
.
ÜÜ 
	Aggregate
ÜÜ  
(
ÜÜ  !

CrudAction
ÜÜ! +
.
ÜÜ+ ,
None
ÜÜ, 0
,
ÜÜ0 1
(
ÜÜ2 3
acc
ÜÜ3 6
,
ÜÜ6 7
p
ÜÜ8 9
)
ÜÜ9 :
=>
ÜÜ; =
acc
ÜÜ> A
|
ÜÜB C
p
ÜÜD E
.
ÜÜE F
ToCrudAction
ÜÜF R
(
ÜÜR S
)
ÜÜS T
)
ÜÜT U
,
ÜÜU V
StringComparer
áá 
.
áá 
OrdinalIgnoreCase
áá 0
)
áá0 1
;
áá1 2
var
ââ 
directFlags
ââ 
=
ââ 
directPermissions
ââ +
.
ää 
GroupBy
ää 
(
ää 
p
ää 
=>
ää 
p
ää 
.
ää 
PageKey
ää #
,
ää# $
StringComparer
ää% 3
.
ää3 4
OrdinalIgnoreCase
ää4 E
)
ääE F
.
ãã 
ToDictionary
ãã 
(
ãã 
g
åå 
=>
åå 
g
åå 
.
åå 
Key
åå 
,
åå 
g
çç 
=>
çç 
g
çç 
.
çç 
	Aggregate
çç  
(
çç  !

CrudAction
çç! +
.
çç+ ,
None
çç, 0
,
çç0 1
(
çç2 3
acc
çç3 6
,
çç6 7
p
çç8 9
)
çç9 :
=>
çç; =
acc
çç> A
|
ççB C
p
ççD E
.
ççE F
ToCrudAction
ççF R
(
ççR S
)
ççS T
)
ççT U
,
ççU V
StringComparer
éé 
.
éé 
OrdinalIgnoreCase
éé 0
)
éé0 1
;
éé1 2
var
êê 
	pageFlags
êê 
=
êê 
new
êê 

Dictionary
êê &
<
êê& '
string
êê' -
,
êê- .

CrudAction
êê/ 9
>
êê9 :
(
êê: ;
StringComparer
êê; I
.
êêI J
OrdinalIgnoreCase
êêJ [
)
êê[ \
;
êê\ ]
foreach
ëë 
(
ëë 
var
ëë 
page
ëë 
in
ëë 
ModuleCatalog
ëë *
.
ëë* +
TenantPages
ëë+ 6
)
ëë6 7
{
íí 	
if
ìì 
(
ìì 
!
ìì 
enabledPages
ìì 
.
ìì 
Contains
ìì &
(
ìì& '
page
ìì' +
.
ìì+ ,
Key
ìì, /
)
ìì/ 0
)
ìì0 1
{
îî 
	pageFlags
ïï 
[
ïï 
page
ïï 
.
ïï 
Key
ïï "
]
ïï" #
=
ïï$ %

CrudAction
ïï& 0
.
ïï0 1
None
ïï1 5
;
ïï5 6
continue
ññ 
;
ññ 
}
óó 
if
ôô 
(
ôô 
isTenantAdmin
ôô 
)
ôô 
{
öö 
	pageFlags
õõ 
[
õõ 
page
õõ 
.
õõ 
Key
õõ "
]
õõ" #
=
õõ$ %

CrudAction
õõ& 0
.
õõ0 1
Full
õõ1 5
;
õõ5 6
continue
úú 
;
úú 
}
ùù 
var
üü 
flags
üü 
=
üü 

CrudAction
üü "
.
üü" #
None
üü# '
;
üü' (
if
†† 
(
†† 
	roleFlags
†† 
.
†† 
TryGetValue
†† %
(
††% &
page
††& *
.
††* +
Key
††+ .
,
††. /
out
††0 3
var
††4 7
roleFlag
††8 @
)
††@ A
)
††A B
flags
††C H
|=
††I K
roleFlag
††L T
;
††T U
if
°° 
(
°° 
directFlags
°° 
.
°° 
TryGetValue
°° '
(
°°' (
page
°°( ,
.
°°, -
Key
°°- 0
,
°°0 1
out
°°2 5
var
°°6 9

directFlag
°°: D
)
°°D E
)
°°E F
flags
°°G L
|=
°°M O

directFlag
°°P Z
;
°°Z [
	pageFlags
¢¢ 
[
¢¢ 
page
¢¢ 
.
¢¢ 
Key
¢¢ 
]
¢¢ 
=
¢¢  !
flags
¢¢" '
;
¢¢' (
}
££ 	
return
•• 
_cache
•• 
[
•• 
userId
•• 
]
•• 
=
•• 
new
••  # 
UserAccessSnapshot
••$ 6
(
••6 7
isAuthenticated
¶¶ 
:
¶¶ 
true
¶¶ !
,
¶¶! "
isHost
ßß 
:
ßß 
false
ßß 
,
ßß 
tenantId
®® 
:
®® 
tenantId
®® 
,
®® 

tenantSlug
©© 
:
©© 
tenant
©© 
.
©© 
Slug
©© #
,
©©# $
modules
™™ 
:
™™ 
enabledModules
™™ #
,
™™# $
pages
´´ 
:
´´ 
	pageFlags
´´ 
)
´´ 
;
´´ 
}
¨¨ 
public
ÆÆ 

async
ÆÆ 
Task
ÆÆ 
<
ÆÆ 
bool
ÆÆ 
>
ÆÆ  
HasPermissionAsync
ÆÆ .
(
ÆÆ. /
Guid
ØØ 
userId
ØØ 
,
ØØ 
string
∞∞ 
pageKey
∞∞ 
,
∞∞ 

CrudAction
±± 
action
±± 
,
±± 
CancellationToken
≤≤ 
cancellationToken
≤≤ +
=
≤≤, -
default
≤≤. 5
)
≤≤5 6
{
≥≥ 
var
¥¥ 
snapshot
¥¥ 
=
¥¥ 
await
¥¥ 
GetSnapshotAsync
¥¥ -
(
¥¥- .
userId
¥¥. 4
,
¥¥4 5
cancellationToken
¥¥6 G
)
¥¥G H
;
¥¥H I
return
µµ 
snapshot
µµ 
.
µµ 
Can
µµ 
(
µµ 
pageKey
µµ #
,
µµ# $
action
µµ% +
)
µµ+ ,
;
µµ, -
}
∂∂ 
public
∏∏ 

async
∏∏ 
Task
∏∏ 
<
∏∏ 
bool
∏∏ 
>
∏∏ "
IsModuleEnabledAsync
∏∏ 0
(
∏∏0 1
Guid
ππ 
userId
ππ 
,
ππ 
string
∫∫ 
	moduleKey
∫∫ 
,
∫∫ 
CancellationToken
ªª 
cancellationToken
ªª +
=
ªª, -
default
ªª. 5
)
ªª5 6
{
ºº 
var
ΩΩ 
snapshot
ΩΩ 
=
ΩΩ 
await
ΩΩ 
GetSnapshotAsync
ΩΩ -
(
ΩΩ- .
userId
ΩΩ. 4
,
ΩΩ4 5
cancellationToken
ΩΩ6 G
)
ΩΩG H
;
ΩΩH I
if
øø 

(
øø 
snapshot
øø 
.
øø 
IsHost
øø 
)
øø 
{
¿¿ 	
return
¡¡ 
ModuleCatalog
¡¡  
.
¡¡  !
HostModules
¡¡! ,
.
¡¡, -
Any
¡¡- 0
(
¡¡0 1
m
¡¡1 2
=>
¡¡3 5
string
¬¬ 
.
¬¬ 
Equals
¬¬ 
(
¬¬ 
m
¬¬ 
.
¬¬  
Key
¬¬  #
,
¬¬# $
	moduleKey
¬¬% .
,
¬¬. /
StringComparison
¬¬0 @
.
¬¬@ A
OrdinalIgnoreCase
¬¬A R
)
¬¬R S
)
¬¬S T
;
¬¬T U
}
√√ 	
return
≈≈ 
snapshot
≈≈ 
.
≈≈ 
IsModuleEnabled
≈≈ '
(
≈≈' (
	moduleKey
≈≈( 1
)
≈≈1 2
;
≈≈2 3
}
∆∆ 
}«« ò'
aC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Common\Models\UserAccessSnapshot.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Common  &
.& '
Models' -
;- .
public 
sealed 
class 
UserAccessSnapshot &
{		 
private

 
readonly

 
IReadOnlyDictionary

 (
<

( )
string

) /
,

/ 0
bool

1 5
>

5 6
_modules

7 ?
;

? @
private 
readonly 
IReadOnlyDictionary (
<( )
string) /
,/ 0

CrudAction1 ;
>; <
_pages= C
;C D
public 

UserAccessSnapshot 
( 
bool 
isAuthenticated 
, 
bool 
isHost 
, 
Guid 
? 
tenantId 
, 
string 
? 

tenantSlug 
, 
IReadOnlyDictionary 
< 
string "
," #
bool$ (
>( )
?) *
modules+ 2
=3 4
null5 9
,9 :
IReadOnlyDictionary 
< 
string "
," #

CrudAction$ .
>. /
?/ 0
pages1 6
=7 8
null9 =
)= >
{ 
IsAuthenticated 
= 
isAuthenticated )
;) *
IsHost 
= 
isHost 
; 
TenantId 
= 
tenantId 
; 

TenantSlug 
= 

tenantSlug 
;  
_modules 
= 
modules 
?? 
new !

Dictionary" ,
<, -
string- 3
,3 4
bool5 9
>9 :
(: ;
StringComparer; I
.I J
OrdinalIgnoreCaseJ [
)[ \
;\ ]
_pages 
= 
pages 
?? 
new 

Dictionary (
<( )
string) /
,/ 0

CrudAction1 ;
>; <
(< =
StringComparer= K
.K L
OrdinalIgnoreCaseL ]
)] ^
;^ _
} 
public 

bool 
IsAuthenticated 
{  !
get" %
;% &
}' (
public 

bool 
IsHost 
{ 
get 
; 
} 
public 

Guid 
? 
TenantId 
{ 
get 
;  
}! "
public   

string   
?   

TenantSlug   
{   
get    #
;  # $
}  % &
public"" 

IReadOnlyDictionary"" 
<"" 
string"" %
,""% &
bool""' +
>""+ ,
Modules""- 4
=>""5 7
_modules""8 @
;""@ A
public## 

IReadOnlyDictionary## 
<## 
string## %
,##% &

CrudAction##' 1
>##1 2
Pages##3 8
=>##9 ;
_pages##< B
;##B C
public%% 

static%% 
UserAccessSnapshot%% $
	Anonymous%%% .
{%%/ 0
get%%1 4
;%%4 5
}%%6 7
=%%8 9
new&& 
(&& 
false&& 
,&& 
false&& 
,&& 
null&& 
,&& 
null&&  $
)&&$ %
;&&% &
public(( 

bool(( 
IsModuleEnabled(( 
(((  
string((  &
	moduleKey((' 0
)((0 1
=>((2 4
_modules)) 
.)) 
TryGetValue)) 
()) 
	moduleKey)) &
,))& '
out))( +
var)), /
enabled))0 7
)))7 8
&&))9 ;
enabled))< C
;))C D
public++ 


CrudAction++ 
PermissionFor++ #
(++# $
string++$ *
pageKey+++ 2
)++2 3
=>++4 6
_pages,, 
.,, 
TryGetValue,, 
(,, 
pageKey,, "
,,," #
out,,$ '
var,,( +
action,,, 2
),,2 3
?,,4 5
action,,6 <
:,,= >

CrudAction,,? I
.,,I J
None,,J N
;,,N O
public.. 

bool.. 
Can.. 
(.. 
string.. 
pageKey.. "
,.." #

CrudAction..$ .
action../ 5
)..5 6
=>..7 9
PermissionFor// 
(// 
pageKey// 
)// 
.// 
Has// "
(//" #
action//# )
)//) *
;//* +
}00 ◊"
UC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Common\Models\Result.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Common  &
.& '
Models' -
;- .
public 
class 
Result 
{ 
public 

bool 
	Succeeded 
{ 
get 
;  
	protected! *
init+ /
;/ 0
}1 2
public 

string 
? 
Error 
{ 
get 
; 
	protected  )
init* .
;. /
}0 1
public 

IReadOnlyList 
< 
string 
>  
Errors! '
{( )
get* -
;- .
	protected/ 8
init9 =
;= >
}? @
=A B
[C D
]D E
;E F
public		 

static		 
Result		 
Ok		 
(		 
)		 
=>		  
new		! $
(		$ %
)		% &
{		' (
	Succeeded		) 2
=		3 4
true		5 9
}		: ;
;		; <
public

 

static

 
Result

 
Fail

 
(

 
string

 $
error

% *
,

* +
params

, 2
string

3 9
[

9 :
]

: ;
errors

< B
)

B C
=>

D F
new 
( 
) 
{ 
	Succeeded 
= 
false !
,! "
Error# (
=) *
error+ 0
,0 1
Errors2 8
=9 :
errors; A
.A B
LengthB H
>I J
$numK L
?M N
errorsO U
:V W
[X Y
errorY ^
]^ _
}` a
;a b
} 
public 
sealed 
class 
Result 
< 
T 
> 
: 
Result  &
{ 
public 

T 
? 
Value 
{ 
get 
; 
private "
init# '
;' (
}) *
public 

static 
Result 
< 
T 
> 
Ok 
( 
T  
value! &
)& '
=>( *
new+ .
(. /
)/ 0
{1 2
	Succeeded3 <
== >
true? C
,C D
ValueE J
=K L
valueM R
}S T
;T U
public 

static 
new 
Result 
< 
T 
> 
Fail  $
($ %
string% +
error, 1
,1 2
params3 9
string: @
[@ A
]A B
errorsC I
)I J
=>K M
new 
( 
) 
{ 
	Succeeded 
= 
false !
,! "
Error# (
=) *
error+ 0
,0 1
Errors2 8
=9 :
errors; A
.A B
LengthB H
>I J
$numK L
?M N
errorsO U
:V W
[X Y
errorY ^
]^ _
}` a
;a b
} 
public 
sealed 
record 
PagedResult  
<  !
T! "
>" #
(# $
IReadOnlyList$ 1
<1 2
T2 3
>3 4
Items5 :
,: ;
int< ?
Page@ D
,D E
intF I
PageSizeJ R
,R S
intT W

TotalCountX b
)b c
{ 
public 

int 

TotalPages 
=> 
PageSize %
<=& (
$num) *
?+ ,
$num- .
:/ 0
(1 2
int2 5
)5 6
Math6 :
.: ;
Ceiling; B
(B C

TotalCountC M
/N O
(P Q
doubleQ W
)W X
PageSizeX `
)` a
;a b
} ±
]C:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Common\Models\CrudPermission.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Common  &
.& '
Models' -
;- .
public 
sealed 
record 
CrudPermission #
(# $
bool$ (
	CanCreate) 2
,2 3
bool4 8
CanRead9 @
,@ A
boolB F
	CanUpdateG P
,P Q
boolR V
	CanDeleteW `
)` a
{ 
public 

static 
readonly 
CrudPermission )
None* .
=/ 0
new1 4
(4 5
false5 :
,: ;
false< A
,A B
falseC H
,H I
falseJ O
)O P
;P Q
public 

static 
readonly 
CrudPermission )
Full* .
=/ 0
new1 4
(4 5
true5 9
,9 :
true; ?
,? @
trueA E
,E F
trueG K
)K L
;L M
public

 


CrudAction

 
ToAction

 
(

 
)

  
=>

! # 
CrudActionExtensions 
. 
	FromFlags &
(& '
	CanCreate' 0
,0 1
CanRead2 9
,9 :
	CanUpdate; D
,D E
	CanDeleteF O
)O P
;P Q
public 

static 
CrudPermission  
From! %
(% &

CrudAction& 0
action1 7
)7 8
=>9 ;
new 
( 
action 
. 
	CanCreate 
( 
) 
, 
action  &
.& '
CanRead' .
(. /
)/ 0
,0 1
action2 8
.8 9
	CanUpdate9 B
(B C
)C D
,D E
actionF L
.L M
	CanDeleteM V
(V W
)W X
)X Y
;Y Z
public 

CrudPermission 
Union 
(  
CrudPermission  .
other/ 4
)4 5
=>6 8
new 
( 
	CanCreate 
|| 
other 
. 
	CanCreate (
,( )
CanRead 
|| 
other 
. 
CanRead $
,$ %
	CanUpdate 
|| 
other 
. 
	CanUpdate (
,( )
	CanDelete 
|| 
other 
. 
	CanDelete (
)( )
;) *
} ƒ
_C:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Common\Interfaces\ITenantStore.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Common  &
.& '

Interfaces' 1
;1 2
public 
sealed 
record 

TenantInfo 
(  
Guid  $
Id% '
,' (
string) /
Name0 4
,4 5
string6 <
Slug= A
,A B
boolC G
IsActiveH P
)P Q
;Q R
public 
	interface 
ITenantStore 
{ 
Task 
< 	

TenantInfo	 
? 
> 
GetByIdAsync "
(" #
Guid# '
tenantId( 0
,0 1
CancellationToken2 C
cancellationTokenD U
=V W
defaultX _
)_ `
;` a
Task 
< 	

TenantInfo	 
? 
> 
GetBySlugAsync $
($ %
string% +
slug, 0
,0 1
CancellationToken2 C
cancellationTokenD U
=V W
defaultX _
)_ `
;` a
Task		 
<		 	
IReadOnlyList			 
<		 

TenantInfo		 !
>		! "
>		" #
GetAllAsync		$ /
(		/ 0
CancellationToken		0 A
cancellationToken		B S
=		T U
default		V ]
)		] ^
;		^ _
}

 ë

aC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Common\Interfaces\ITenantContext.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Common  &
.& '

Interfaces' 1
;1 2
public 
	interface 
ITenantContext 
{ 
Guid 
? 	
TenantId
 
{ 
get 
; 
} 
string		 

?		
 

TenantSlug		 
{		 
get		 
;		 
}		 
bool

 
IsHost

	 
{

 
get

 
;

 
}

 
bool 
	HasTenant	 
=> 
TenantId 
. 
HasValue '
;' (
} 
public 
	interface  
ITenantContextSetter %
{ 
void 
	SetTenant	 
( 
Guid 
tenantId  
,  !
string" (
?( )
slug* .
). /
;/ 0
void 
SetHost	 
( 
) 
; 
void 
Clear	 
( 
) 
; 
} Ù
dC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Common\Interfaces\ISecurityServices.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Common  &
.& '

Interfaces' 1
;1 2
public 
	interface 
IPasswordHasher  
{ 
string 

Hash 
( 
string 
password 
)  
;  !
bool 
Verify	 
( 
string 
password 
,  
string! '
passwordHash( 4
)4 5
;5 6
} 
public		 
	interface		 
IDateTimeProvider		 "
{

 
DateTime 
UtcNow 
{ 
get 
; 
} 
} ß
eC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Common\Interfaces\IPermissionService.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Common  &
.& '

Interfaces' 1
;1 2
public

 
	interface

 
IPermissionService

 #
{ 
Task 
< 	
UserAccessSnapshot	 
> 
GetSnapshotAsync -
(- .
Guid. 2
userId3 9
,9 :
CancellationToken; L
cancellationTokenM ^
=_ `
defaulta h
)h i
;i j
Task 
< 	
bool	 
> 
HasPermissionAsync !
(! "
Guid" &
userId' -
,- .
string/ 5
pageKey6 =
,= >

CrudAction? I
actionJ P
,P Q
CancellationTokenR c
cancellationTokend u
=v w
defaultx 
)	 Ä
;
Ä Å
Task 
< 	
bool	 
>  
IsModuleEnabledAsync #
(# $
Guid$ (
userId) /
,/ 0
string1 7
	moduleKey8 A
,A B
CancellationTokenC T
cancellationTokenU f
=g h
defaulti p
)p q
;q r
} ú	
fC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Common\Interfaces\ICurrentUserService.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Common  &
.& '

Interfaces' 1
;1 2
public 
	interface 
ICurrentUserService $
{ 
Guid 
? 	
UserId
 
{ 
get 
; 
} 
string 

?
 
UserName 
{ 
get 
; 
} 
string 

?
 
DisplayName 
{ 
get 
; 
}  
Guid 
? 	
TenantId
 
{ 
get 
; 
} 
string		 

?		
 

TenantSlug		 
{		 
get		 
;		 
}		 
bool

 
IsHost

	 
{

 
get

 
;

 
}

 
bool 
IsAuthenticated	 
{ 
get 
; 
}  !
} ¶
hC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Common\Interfaces\IApplicationDbContext.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Common  &
.& '

Interfaces' 1
;1 2
public 
	interface !
IApplicationDbContext &
{ 
DbSet 	
<	 

Tenant
 
> 
Tenants 
{ 
get 
;  
}! "
DbSet 	
<	 

AppUser
 
> 
Users 
{ 
get 
; 
}  !
DbSet 	
<	 

AppRole
 
> 
Roles 
{ 
get 
; 
}  !
DbSet 	
<	 

UserRole
 
> 
	UserRoles 
{ 
get  #
;# $
}% &
DbSet 	
<	 

RolePermission
 
> 
RolePermissions )
{* +
get, /
;/ 0
}1 2
DbSet 	
<	 

UserPermission
 
> 
UserPermissions )
{* +
get, /
;/ 0
}1 2
DbSet 	
<	 

TenantModule
 
> 
TenantModules %
{& '
get( +
;+ ,
}- .
DbSet 	
<	 


TenantPage
 
> 
TenantPages !
{" #
get$ '
;' (
}) *
DbSet 	
<	 

AuditLog
 
> 
	AuditLogs 
{ 
get  #
;# $
}% &
DbSet 	
<	 

Customer
 
> 
	Customers 
{ 
get  #
;# $
}% &
DbSet 	
<	 

Contact
 
> 
Contacts 
{ 
get !
;! "
}# $
DbSet 	
<	 

Lead
 
> 
Leads 
{ 
get 
; 
} 
DbSet 	
<	 

Opportunity
 
> 
Opportunities $
{% &
get' *
;* +
}, -
DbSet 	
<	 


Department
 
> 
Departments !
{" #
get$ '
;' (
}) *
DbSet 	
<	 

Employee
 
> 
	Employees 
{ 
get  #
;# $
}% &
Task   
<   	
int  	 
>   
SaveChangesAsync   
(   
CancellationToken   0
cancellationToken  1 B
=  C D
default  E L
)  L M
;  M N
}!! ’
`C:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Common\Exceptions\AppExceptions.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Common  &
.& '

Exceptions' 1
;1 2
public 
abstract 
class 
AppException "
:# $
	Exception% .
{ 
	protected 
AppException 
( 
string !
message" )
)) *
:+ ,
base- 1
(1 2
message2 9
)9 :
{; <
}= >
} 
public 
sealed 
class 
NotFoundException %
:& '
AppException( 4
{		 
public

 

NotFoundException

 
(

 
string

 #
message

$ +
)

+ ,
:

- .
base

/ 3
(

3 4
message

4 ;
)

; <
{

= >
}

? @
public 

NotFoundException 
( 
string #
entity$ *
,* +
object, 2
key3 6
)6 7
:8 9
base: >
(> ?
$"? A
{A B
entityB H
}H I
$strI K
{K L
keyL O
}O P
$strP `
"` a
)a b
{c d
}e f
} 
public 
sealed 
class 
ForbiddenException &
:' (
AppException) 5
{ 
public 

ForbiddenException 
( 
string $
message% ,
=- .
$str/ c
)c d
:e f
baseg k
(k l
messagel s
)s t
{u v
}w x
} 
public 
sealed 
class &
TenantNotResolvedException .
:/ 0
AppException1 =
{ 
public 
&
TenantNotResolvedException %
(% &
string& ,
message- 4
=5 6
$str7 h
)h i
:j k
basel p
(p q
messageq x
)x y
{z {
}| }
} 
public 
sealed 
class "
ValidationAppException *
:+ ,
AppException- 9
{ 
public 
"
ValidationAppException !
(! "
string" (
message) 0
)0 1
:2 3
base4 8
(8 9
message9 @
)@ A
=>B D
ErrorsE K
=L M
[N O
messageO V
]V W
;W X
public 
"
ValidationAppException !
(! "
IEnumerable" -
<- .
string. 4
>4 5
errors6 <
)< =
: 	
base
 
( 
string 
. 
Join 
( 
$str 
, 
errors  &
)& '
)' (
=>) +
Errors, 2
=3 4
errors5 ;
.; <
ToList< B
(B C
)C D
;D E
public 

IReadOnlyList 
< 
string 
>  
Errors! '
{( )
get* -
;- .
}/ 0
}   à
dC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Common\Behaviors\ValidationBehavior.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Common  &
.& '
	Behaviors' 0
;0 1
public 
sealed 
class 
ValidationBehavior &
<& '
TRequest' /
,/ 0
	TResponse1 :
>: ;
:< =
IPipelineBehavior> O
<O P
TRequestP X
,X Y
	TResponseZ c
>c d
where 	
TRequest
 
: 
notnull 
{ 
private 
readonly 
IEnumerable  
<  !

IValidator! +
<+ ,
TRequest, 4
>4 5
>5 6
_validators7 B
;B C
public 

ValidationBehavior 
( 
IEnumerable )
<) *

IValidator* 4
<4 5
TRequest5 =
>= >
>> ?

validators@ J
)J K
{ 
_validators 
= 

validators  
;  !
} 
public 

async 
Task 
< 
	TResponse 
>  
Handle! '
(' (
TRequest 
request 
, "
RequestHandlerDelegate 
< 
	TResponse (
>( )
next* .
,. /
CancellationToken 
cancellationToken +
)+ ,
{ 
if 

( 
! 
_validators 
. 
Any 
( 
) 
) 
{ 	
return 
await 
next 
( 
) 
;  
} 	
var 
context 
= 
new 
ValidationContext +
<+ ,
TRequest, 4
>4 5
(5 6
request6 =
)= >
;> ?
var   
results   
=   
await   
Task    
.    !
WhenAll  ! (
(  ( )
_validators!! 
.!! 
Select!! 
(!! 
v!!  
=>!!! #
v!!$ %
.!!% &
ValidateAsync!!& 3
(!!3 4
context!!4 ;
,!!; <
cancellationToken!!= N
)!!N O
)!!O P
)!!P Q
;!!Q R
var## 
failures## 
=## 
results## 
.$$ 

SelectMany$$ 
($$ 
r$$ 
=>$$ 
r$$ 
.$$ 
Errors$$ %
)$$% &
.%% 
Where%% 
(%% 
f%% 
=>%% 
f%% 
is%% 
not%%  
null%%! %
)%%% &
.&& 
Select&& 
(&& 
f&& 
=>&& 
f&& 
.&& 
ErrorMessage&& '
)&&' (
.'' 
Distinct'' 
('' 
)'' 
.(( 
ToList(( 
((( 
)(( 
;(( 
if** 

(** 
failures** 
.** 
Count** 
>** 
$num** 
)** 
{++ 	
throw,, 
new,, "
ValidationAppException,, ,
(,,, -
failures,,- 5
),,5 6
;,,6 7
}-- 	
return// 
await// 
next// 
(// 
)// 
;// 
}00 
}11 ª6
sC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Administration\Validators\AdministrationValidators.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Administration  .
.. /

Validators/ 9
;9 :
public 
sealed 
class (
CreateTenantRequestValidator 0
:1 2
AbstractValidator3 D
<D E
CreateTenantRequestE X
>X Y
{ 
public 
(
CreateTenantRequestValidator '
(' (
)( )
{		 
RuleFor

 
(

 
x

 
=>

 
x

 
.

 
Name

 
)

 
.

 
NotEmpty

 %
(

% &
)

& '
.

' (
MaximumLength

( 5
(

5 6
$num

6 9
)

9 :
;

: ;
RuleFor 
( 
x 
=> 
x 
. 
Slug 
) 
. 
NotEmpty 
( 
) 
. 
MaximumLength 
( 
$num 
) 
. 
Matches 
( 
$str 1
)1 2
. 
WithMessage 
( 
$str `
)` a
;a b
RuleFor 
( 
x 
=> 
x 
. 
AdminDisplayName '
)' (
.( )
NotEmpty) 1
(1 2
)2 3
.3 4
MaximumLength4 A
(A B
$numB E
)E F
;F G
RuleFor 
( 
x 
=> 
x 
. 

AdminEmail !
)! "
." #
NotEmpty# +
(+ ,
), -
.- .
EmailAddress. :
(: ;
); <
.< =
MaximumLength= J
(J K
$numK N
)N O
;O P
RuleFor 
( 
x 
=> 
x 
. 
AdminPassword $
)$ %
.% &
NotEmpty& .
(. /
)/ 0
.0 1
MinimumLength1 >
(> ?
$num? @
)@ A
.A B
MaximumLengthB O
(O P
$numP S
)S T
;T U
RuleFor 
( 
x 
=> 
x 
. 
EnabledModules %
)% &
.& '
NotNull' .
(. /
)/ 0
;0 1
} 
} 
public 
sealed 
class ,
 CreateTenantUserRequestValidator 4
:5 6
AbstractValidator7 H
<H I#
CreateTenantUserRequestI `
>` a
{ 
public 
,
 CreateTenantUserRequestValidator +
(+ ,
), -
{ 
RuleFor 
( 
x 
=> 
x 
. 
DisplayName "
)" #
.# $
NotEmpty$ ,
(, -
)- .
.. /
MaximumLength/ <
(< =
$num= @
)@ A
;A B
RuleFor 
( 
x 
=> 
x 
. 
Email 
) 
. 
NotEmpty &
(& '
)' (
.( )
EmailAddress) 5
(5 6
)6 7
.7 8
MaximumLength8 E
(E F
$numF I
)I J
;J K
RuleFor 
( 
x 
=> 
x 
. 
Password 
)  
.  !
NotEmpty! )
() *
)* +
.+ ,
MinimumLength, 9
(9 :
$num: ;
); <
.< =
MaximumLength= J
(J K
$numK N
)N O
;O P
} 
} 
public!! 
sealed!! 
class!! !
LoginRequestValidator!! )
:!!* +
AbstractValidator!!, =
<!!= >
LoginRequest!!> J
>!!J K
{"" 
public## 
!
LoginRequestValidator##  
(##  !
)##! "
{$$ 
RuleFor%% 
(%% 
x%% 
=>%% 
x%% 
.%% 
Email%% 
)%% 
.%% 
NotEmpty%% &
(%%& '
)%%' (
.%%( )
EmailAddress%%) 5
(%%5 6
)%%6 7
;%%7 8
RuleFor&& 
(&& 
x&& 
=>&& 
x&& 
.&& 
Password&& 
)&&  
.&&  !
NotEmpty&&! )
(&&) *
)&&* +
;&&+ ,
RuleFor'' 
('' 
x'' 
=>'' 
x'' 
.'' 

TenantSlug'' !
)''! "
.''" #
MaximumLength''# 0
(''0 1
$num''1 3
)''3 4
;''4 5
}(( 
})) 
public++ 
sealed++ 
class++ ,
 SaveTenantAccessRequestValidator++ 4
:++5 6
AbstractValidator++7 H
<++H I#
SaveTenantAccessRequest++I `
>++` a
{,, 
public-- 
,
 SaveTenantAccessRequestValidator-- +
(--+ ,
)--, -
{.. 
RuleFor// 
(// 
x// 
=>// 
x// 
.// 
TenantId// 
)//  
.//  !
NotEmpty//! )
(//) *
)//* +
;//+ ,
}00 
}11 
public33 
sealed33 
class33 /
#SaveUserPermissionsRequestValidator33 7
:338 9
AbstractValidator33: K
<33K L&
SaveUserPermissionsRequest33L f
>33f g
{44 
public55 
/
#SaveUserPermissionsRequestValidator55 .
(55. /
)55/ 0
{66 
RuleFor77 
(77 
x77 
=>77 
x77 
.77 
UserId77 
)77 
.77 
NotEmpty77 '
(77' (
)77( )
;77) *
RuleForEach88 
(88 
x88 
=>88 
x88 
.88 
Rows88 
)88  
.88  !

ChildRules88! +
(88+ ,
row88, /
=>880 2
{99 	
row:: 
.:: 
RuleFor:: 
(:: 
r:: 
=>:: 
r:: 
.:: 
PageKey:: &
)::& '
.::' (
NotEmpty::( 0
(::0 1
)::1 2
;::2 3
};; 	
);;	 

;;;
 
}<< 
}== ß—
nC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Administration\Services\UserManagementService.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Administration  .
.. /
Services/ 7
;7 8
public 
sealed 
class !
UserManagementService )
:* +"
IUserManagementService, B
{ 
private 
readonly !
IApplicationDbContext *
_db+ .
;. /
private 
readonly 
IPasswordHasher $
_passwordHasher% 4
;4 5
private 
readonly 
IPermissionService '
_permissions( 4
;4 5
private 
readonly 
IAuditService "
_audit# )
;) *
private 
readonly 
IDateTimeProvider &
_clock' -
;- .
public 
!
UserManagementService  
(  !!
IApplicationDbContext 
db  
,  !
IPasswordHasher 
passwordHasher &
,& '
IPermissionService 
permissions &
,& '
IAuditService 
audit 
, 
IDateTimeProvider 
clock 
)  
{ 
_db 
= 
db 
; 
_passwordHasher   
=   
passwordHasher   (
;  ( )
_permissions!! 
=!! 
permissions!! "
;!!" #
_audit"" 
="" 
audit"" 
;"" 
_clock## 
=## 
clock## 
;## 
}$$ 
public&& 

async&& 
Task&& 
<&& 
IReadOnlyList&& #
<&&# $
UserDto&&$ +
>&&+ ,
>&&, -
GetUsersAsync&&. ;
(&&; <
Guid&&< @
tenantId&&A I
,&&I J
CancellationToken&&K \
cancellationToken&&] n
=&&o p
default&&q x
)&&x y
{'' 
var(( 
users(( 
=(( 
await(( 
_db(( 
.(( 
Users(( #
.)) 
IgnoreQueryFilters)) 
())  
)))  !
.** 
AsNoTracking** 
(** 
)** 
.++ 
Where++ 
(++ 
u++ 
=>++ 
u++ 
.++ 
TenantId++ "
==++# %
tenantId++& .
&&++/ 1
!++2 3
u++3 4
.++4 5
	IsDeleted++5 >
)++> ?
.,, 
OrderByDescending,, 
(,, 
u,,  
=>,,! #
u,,$ %
.,,% &
IsActive,,& .
),,. /
.-- 
ThenBy-- 
(-- 
u-- 
=>-- 
u-- 
.-- 
DisplayName-- &
)--& '
... 
ToListAsync.. 
(.. 
cancellationToken.. *
)..* +
;..+ ,
var00 
userIds00 
=00 
users00 
.00 
Select00 "
(00" #
u00# $
=>00% '
u00( )
.00) *
Id00* ,
)00, -
.00- .
ToList00. 4
(004 5
)005 6
;006 7
var22 
	roleLinks22 
=22 
await22 
_db22 !
.22! "
	UserRoles22" +
.33 
IgnoreQueryFilters33 
(33  
)33  !
.44 
AsNoTracking44 
(44 
)44 
.55 
Where55 
(55 
ur55 
=>55 
userIds55  
.55  !
Contains55! )
(55) *
ur55* ,
.55, -
UserId55- 3
)553 4
)554 5
.66 
ToListAsync66 
(66 
cancellationToken66 *
)66* +
;66+ ,
var88 
roleIds88 
=88 
	roleLinks88 
.88  
Select88  &
(88& '
r88' (
=>88) +
r88, -
.88- .
RoleId88. 4
)884 5
.885 6
Distinct886 >
(88> ?
)88? @
.88@ A
ToList88A G
(88G H
)88H I
;88I J
var:: 
roles:: 
=:: 
await:: 
_db:: 
.:: 
Roles:: #
.;; 
IgnoreQueryFilters;; 
(;;  
);;  !
.<< 
AsNoTracking<< 
(<< 
)<< 
.== 
Where== 
(== 
r== 
=>== 
roleIds== 
.==  
Contains==  (
(==( )
r==) *
.==* +
Id==+ -
)==- .
&&==/ 1
!==2 3
r==3 4
.==4 5
	IsDeleted==5 >
)==> ?
.>> 
ToDictionaryAsync>> 
(>> 
r>>  
=>>>! #
r>>$ %
.>>% &
Id>>& (
,>>( )
r>>* +
=>>>, .
r>>/ 0
.>>0 1
Name>>1 5
,>>5 6
cancellationToken>>7 H
)>>H I
;>>I J
var@@ 
rolesByUser@@ 
=@@ 
	roleLinks@@ #
.AA 
GroupByAA 
(AA 
rAA 
=>AA 
rAA 
.AA 
UserIdAA "
)AA" #
.BB 
ToDictionaryBB 
(BB 
gCC 
=>CC 
gCC 
.CC 
KeyCC 
,CC 
gDD 
=>DD 
(DD 
IReadOnlyListDD #
<DD# $
stringDD$ *
>DD* +
)DD+ ,
gDD, -
.EE 
SelectEE 
(EE 
rEE 
=>EE  
rolesEE! &
.EE& '
GetValueOrDefaultEE' 8
(EE8 9
rEE9 :
.EE: ;
RoleIdEE; A
)EEA B
)EEB C
.FF 
WhereFF 
(FF 
nFF 
=>FF 
nFF  !
isFF" $
notFF% (
nullFF) -
)FF- .
.GG 
SelectGG 
(GG 
nGG 
=>GG  
nGG! "
!GG" #
)GG# $
.HH 
ToListHH 
(HH 
)HH 
)HH 
;HH 
returnJJ 
usersJJ 
.KK 
SelectKK 
(KK 
uKK 
=>KK 
uKK 
.KK 
ToDtoKK  
(KK  !
rolesByUserKK! ,
.KK, -
GetValueOrDefaultKK- >
(KK> ?
uKK? @
.KK@ A
IdKKA C
)KKC D
??KKE G
[KKH I
]KKI J
)KKJ K
)KKK L
.LL 
ToListLL 
(LL 
)LL 
;LL 
}MM 
publicOO 

asyncOO 
TaskOO 
<OO 
UserDtoOO 
>OO 
CreateUserAsyncOO .
(OO. /
GuidPP 
tenantIdPP 
,PP #
CreateTenantUserRequestQQ 
requestQQ  '
,QQ' (
GuidRR 
actorIdRR 
,RR 
CancellationTokenSS 
cancellationTokenSS +
=SS, -
defaultSS. 5
)SS5 6
{TT 
varUU 
tenantUU 
=UU 
awaitUU 
_dbUU 
.UU 
TenantsUU &
.VV 
IgnoreQueryFiltersVV 
(VV  
)VV  !
.WW 
FirstOrDefaultAsyncWW  
(WW  !
tWW! "
=>WW# %
tWW& '
.WW' (
IdWW( *
==WW+ -
tenantIdWW. 6
&&WW7 9
!WW: ;
tWW; <
.WW< =
	IsDeletedWW= F
,WWF G
cancellationTokenWWH Y
)WWY Z
??XX 
throwXX 
newXX 
NotFoundExceptionXX *
(XX* +
nameofXX+ 1
(XX1 2
TenantXX2 8
)XX8 9
,XX9 :
tenantIdXX; C
)XXC D
;XXD E
varZZ 
emailZZ 
=ZZ 
requestZZ 
.ZZ 
EmailZZ !
.ZZ! "
NormalizeEmailZZ" 0
(ZZ0 1
)ZZ1 2
;ZZ2 3
var[[ 
	duplicate[[ 
=[[ 
await[[ 
_db[[ !
.[[! "
Users[[" '
.\\ 
IgnoreQueryFilters\\ 
(\\  
)\\  !
.]] 
AnyAsync]] 
(]] 
u]] 
=>]] 
u]] 
.]] 
TenantId]] %
==]]& (
tenantId]]) 1
&&]]2 4
u]]5 6
.]]6 7
NormalizedEmail]]7 F
==]]G I
email]]J O
&&]]P R
!]]S T
u]]T U
.]]U V
	IsDeleted]]V _
,]]_ `
cancellationToken]]a r
)]]r s
;]]s t
if__ 

(__ 
	duplicate__ 
)__ 
{`` 	
throwaa 
newaa "
ValidationAppExceptionaa ,
(aa, -
$straa- e
)aae f
;aaf g
}bb 	
vardd 
roleNamedd 
=dd 
requestdd 
.dd 
IsTenantAdmindd ,
?dd- .
SystemRoleNamesdd/ >
.dd> ?
TenantAdmindd? J
:ddK L
SystemRoleNamesddM \
.dd\ ]

TenantUserdd] g
;ddg h
varee 
roleee 
=ee 
awaitee 
_dbee 
.ee 
Rolesee "
.ff 
IgnoreQueryFiltersff 
(ff  
)ff  !
.gg 
FirstOrDefaultAsyncgg  
(gg  !
rgg! "
=>gg# %
rgg& '
.gg' (
TenantIdgg( 0
==gg1 3
tenantIdgg4 <
&&gg= ?
rhh& '
.hh' (
Namehh( ,
==hh- /
roleNamehh0 8
&&hh9 ;
!ii& '
rii' (
.ii( )
	IsDeletedii) 2
,ii2 3
cancellationTokenii4 E
)iiE F
;iiF G
ifkk 

(kk 
rolekk 
iskk 
nullkk 
)kk 
{ll 	
rolemm 
=mm 
newmm 
AppRolemm 
{nn 
TenantIdoo 
=oo 
tenantIdoo #
,oo# $
Namepp 
=pp 
roleNamepp 
,pp  
NormalizedNameqq 
=qq  
roleNameqq! )
.qq) *
ToUpperInvariantqq* :
(qq: ;
)qq; <
,qq< =
Descriptionrr 
=rr 
requestrr %
.rr% &
IsTenantAdminrr& 3
?ss 
$strss W
:tt 
$strtt O
,ttO P
IsSystemuu 
=uu 
trueuu 
}vv 
;vv 
_dbww 
.ww 
Rolesww 
.ww 
Addww 
(ww 
roleww 
)ww 
;ww  
}xx 	
varzz 
userzz 
=zz 
newzz 
AppUserzz 
{{{ 	
TenantId|| 
=|| 
tenantId|| 
,||  
Email}} 
=}} 
request}} 
.}} 
Email}} !
.}}! "
Trim}}" &
(}}& '
)}}' (
,}}( )
NormalizedEmail~~ 
=~~ 
email~~ #
,~~# $
DisplayName 
= 
request !
.! "
DisplayName" -
.- .
Trim. 2
(2 3
)3 4
,4 5
PasswordHash
ÄÄ 
=
ÄÄ 
_passwordHasher
ÄÄ *
.
ÄÄ* +
Hash
ÄÄ+ /
(
ÄÄ/ 0
request
ÄÄ0 7
.
ÄÄ7 8
Password
ÄÄ8 @
)
ÄÄ@ A
,
ÄÄA B
IsHost
ÅÅ 
=
ÅÅ 
false
ÅÅ 
,
ÅÅ 
IsActive
ÇÇ 
=
ÇÇ 
true
ÇÇ 
}
ÉÉ 	
;
ÉÉ	 

_db
ÖÖ 
.
ÖÖ 
Users
ÖÖ 
.
ÖÖ 
Add
ÖÖ 
(
ÖÖ 
user
ÖÖ 
)
ÖÖ 
;
ÖÖ 
_db
ÜÜ 
.
ÜÜ 
	UserRoles
ÜÜ 
.
ÜÜ 
Add
ÜÜ 
(
ÜÜ 
new
ÜÜ 
UserRole
ÜÜ &
{
áá 	
UserId
àà 
=
àà 
user
àà 
.
àà 
Id
àà 
,
àà 
RoleId
ââ 
=
ââ 
role
ââ 
.
ââ 
Id
ââ 
,
ââ 
TenantId
ää 
=
ää 
tenantId
ää 
}
ãã 	
)
ãã	 

;
ãã
 
await
çç 
_audit
çç 
.
çç 
LogAsync
çç 
(
çç 
actorId
çç %
,
çç% &
tenantId
çç' /
,
çç/ 0
$str
çç1 >
,
çç> ?
nameof
çç@ F
(
ççF G
AppUser
ççG N
)
ççN O
,
ççO P
user
ççQ U
.
ççU V
Id
ççV X
.
ççX Y
ToString
ççY a
(
çça b
)
ççb c
,
ççc d
$"
éé 
$str
éé 
{
éé 
roleName
éé 
}
éé 
"
éé 
,
éé  
cancellationToken
éé! 2
)
éé2 3
;
éé3 4
await
êê 
_db
êê 
.
êê 
SaveChangesAsync
êê "
(
êê" #
cancellationToken
êê# 4
)
êê4 5
;
êê5 6
return
íí 
user
íí 
.
íí 
ToDto
íí 
(
íí 
[
íí 
roleName
íí #
]
íí# $
)
íí$ %
;
íí% &
}
ìì 
public
ïï 

async
ïï 
Task
ïï 
SetActiveAsync
ïï $
(
ïï$ %
Guid
ññ 
tenantId
ññ 
,
ññ 
Guid
óó 
userId
óó 
,
óó 
bool
òò 
isActive
òò 
,
òò 
Guid
ôô 
actorId
ôô 
,
ôô 
CancellationToken
öö 
cancellationToken
öö +
=
öö, -
default
öö. 5
)
öö5 6
{
õõ 
var
úú 
user
úú 
=
úú 
await
úú 
_db
úú 
.
úú 
Users
úú "
.
ùù  
IgnoreQueryFilters
ùù 
(
ùù  
)
ùù  !
.
ûû !
FirstOrDefaultAsync
ûû  
(
ûû  !
u
ûû! "
=>
ûû# %
u
ûû& '
.
ûû' (
Id
ûû( *
==
ûû+ -
userId
ûû. 4
&&
ûû5 7
u
ûû8 9
.
ûû9 :
TenantId
ûû: B
==
ûûC E
tenantId
ûûF N
&&
ûûO Q
!
ûûR S
u
ûûS T
.
ûûT U
	IsDeleted
ûûU ^
,
ûû^ _
cancellationToken
ûû` q
)
ûûq r
??
üü 
throw
üü 
new
üü 
NotFoundException
üü *
(
üü* +
nameof
üü+ 1
(
üü1 2
AppUser
üü2 9
)
üü9 :
,
üü: ;
userId
üü< B
)
üüB C
;
üüC D
user
°° 
.
°° 
IsActive
°° 
=
°° 
isActive
°°  
;
°°  !
await
££ 
_audit
££ 
.
££ 
LogAsync
££ 
(
££ 
actorId
££ %
,
££% &
tenantId
££' /
,
££/ 0
isActive
££1 9
?
££: ;
$str
££< K
:
££L M
$str
££N _
,
££_ `
nameof
§§ 
(
§§ 
AppUser
§§ 
)
§§ 
,
§§ 
user
§§ !
.
§§! "
Id
§§" $
.
§§$ %
ToString
§§% -
(
§§- .
)
§§. /
,
§§/ 0
null
§§1 5
,
§§5 6
cancellationToken
§§7 H
)
§§H I
;
§§I J
await
•• 
_db
•• 
.
•• 
SaveChangesAsync
•• "
(
••" #
cancellationToken
••# 4
)
••4 5
;
••5 6
}
¶¶ 
public
®® 

async
®® 
Task
®® 
DeleteUserAsync
®® %
(
®®% &
Guid
©© 
tenantId
©© 
,
©© 
Guid
™™ 
userId
™™ 
,
™™ 
Guid
´´ 
actorId
´´ 
,
´´ 
CancellationToken
¨¨ 
cancellationToken
¨¨ +
=
¨¨, -
default
¨¨. 5
)
¨¨5 6
{
≠≠ 
if
ÆÆ 

(
ÆÆ 
userId
ÆÆ 
==
ÆÆ 
actorId
ÆÆ 
)
ÆÆ 
{
ØØ 	
throw
∞∞ 
new
∞∞ $
ValidationAppException
∞∞ ,
(
∞∞, -
$str
∞∞- R
)
∞∞R S
;
∞∞S T
}
±± 	
var
≥≥ 
user
≥≥ 
=
≥≥ 
await
≥≥ 
_db
≥≥ 
.
≥≥ 
Users
≥≥ "
.
¥¥  
IgnoreQueryFilters
¥¥ 
(
¥¥  
)
¥¥  !
.
µµ !
FirstOrDefaultAsync
µµ  
(
µµ  !
u
µµ! "
=>
µµ# %
u
µµ& '
.
µµ' (
Id
µµ( *
==
µµ+ -
userId
µµ. 4
&&
µµ5 7
u
µµ8 9
.
µµ9 :
TenantId
µµ: B
==
µµC E
tenantId
µµF N
&&
µµO Q
!
µµR S
u
µµS T
.
µµT U
	IsDeleted
µµU ^
,
µµ^ _
cancellationToken
µµ` q
)
µµq r
??
∂∂ 
throw
∂∂ 
new
∂∂ 
NotFoundException
∂∂ *
(
∂∂* +
nameof
∂∂+ 1
(
∂∂1 2
AppUser
∂∂2 9
)
∂∂9 :
,
∂∂: ;
userId
∂∂< B
)
∂∂B C
;
∂∂C D
user
∏∏ 
.
∏∏ 
	IsDeleted
∏∏ 
=
∏∏ 
true
∏∏ 
;
∏∏ 
user
ππ 
.
ππ 
DeletedAtUtc
ππ 
=
ππ 
_clock
ππ "
.
ππ" #
UtcNow
ππ# )
;
ππ) *
user
∫∫ 
.
∫∫ 
IsActive
∫∫ 
=
∫∫ 
false
∫∫ 
;
∫∫ 
await
ºº 
_audit
ºº 
.
ºº 
LogAsync
ºº 
(
ºº 
actorId
ºº %
,
ºº% &
tenantId
ºº' /
,
ºº/ 0
$str
ºº1 >
,
ºº> ?
nameof
ºº@ F
(
ººF G
AppUser
ººG N
)
ººN O
,
ººO P
user
ººQ U
.
ººU V
Id
ººV X
.
ººX Y
ToString
ººY a
(
ººa b
)
ººb c
,
ººc d
null
ΩΩ 
,
ΩΩ 
cancellationToken
ΩΩ #
)
ΩΩ# $
;
ΩΩ$ %
await
ææ 
_db
ææ 
.
ææ 
SaveChangesAsync
ææ "
(
ææ" #
cancellationToken
ææ# 4
)
ææ4 5
;
ææ5 6
}
øø 
public
¡¡ 

async
¡¡ 
Task
¡¡ 
<
¡¡ !
PermissionMatrixDto
¡¡ )
>
¡¡) *&
GetPermissionMatrixAsync
¡¡+ C
(
¡¡C D
Guid
¬¬ 
actorId
¬¬ 
,
¬¬ 
Guid
√√ 
userId
√√ 
,
√√ 
CancellationToken
ƒƒ 
cancellationToken
ƒƒ +
=
ƒƒ, -
default
ƒƒ. 5
)
ƒƒ5 6
{
≈≈ 
var
∆∆ 
actor
∆∆ 
=
∆∆ 
await
∆∆ 
_db
∆∆ 
.
∆∆ 
Users
∆∆ #
.
««  
IgnoreQueryFilters
«« 
(
««  
)
««  !
.
»» 
AsNoTracking
»» 
(
»» 
)
»» 
.
…… !
FirstOrDefaultAsync
……  
(
……  !
u
……! "
=>
……# %
u
……& '
.
……' (
Id
……( *
==
……+ -
actorId
……. 5
&&
……6 8
!
……9 :
u
……: ;
.
……; <
	IsDeleted
……< E
,
……E F
cancellationToken
……G X
)
……X Y
??
   
throw
   
new
    
ForbiddenException
   +
(
  + ,
)
  , -
;
  - .
var
ÃÃ 
user
ÃÃ 
=
ÃÃ 
await
ÃÃ 
_db
ÃÃ 
.
ÃÃ 
Users
ÃÃ "
.
ÕÕ  
IgnoreQueryFilters
ÕÕ 
(
ÕÕ  
)
ÕÕ  !
.
ŒŒ 
AsNoTracking
ŒŒ 
(
ŒŒ 
)
ŒŒ 
.
œœ !
FirstOrDefaultAsync
œœ  
(
œœ  !
u
œœ! "
=>
œœ# %
u
œœ& '
.
œœ' (
Id
œœ( *
==
œœ+ -
userId
œœ. 4
&&
œœ5 7
!
œœ8 9
u
œœ9 :
.
œœ: ;
	IsDeleted
œœ; D
,
œœD E
cancellationToken
œœF W
)
œœW X
??
–– 
throw
–– 
new
–– 
NotFoundException
–– *
(
––* +
nameof
––+ 1
(
––1 2
AppUser
––2 9
)
––9 :
,
––: ;
userId
––< B
)
––B C
;
––C D
if
““ 

(
““ 
user
““ 
.
““ 
IsHost
““ 
||
““ 
user
““ 
.
““  
TenantId
““  (
is
““) +
null
““, 0
)
““0 1
{
”” 	
throw
‘‘ 
new
‘‘  
ForbiddenException
‘‘ (
(
‘‘( )
$str
‘‘) X
)
‘‘X Y
;
‘‘Y Z
}
’’ 	
if
◊◊ 

(
◊◊ 
!
◊◊ 
actor
◊◊ 
.
◊◊ 
IsHost
◊◊ 
&&
◊◊ 
actor
◊◊ "
.
◊◊" #
TenantId
◊◊# +
!=
◊◊, .
user
◊◊/ 3
.
◊◊3 4
TenantId
◊◊4 <
)
◊◊< =
{
ÿÿ 	
throw
ŸŸ 
new
ŸŸ  
ForbiddenException
ŸŸ (
(
ŸŸ( )
$str
ŸŸ) X
)
ŸŸX Y
;
ŸŸY Z
}
⁄⁄ 	
var
‹‹ 
tenantId
‹‹ 
=
‹‹ 
user
‹‹ 
.
‹‹ 
TenantId
‹‹ $
.
‹‹$ %
Value
‹‹% *
;
‹‹* +
var
ﬁﬁ 

moduleRows
ﬁﬁ 
=
ﬁﬁ 
await
ﬁﬁ 
_db
ﬁﬁ "
.
ﬁﬁ" #
TenantModules
ﬁﬁ# 0
.
ﬂﬂ  
IgnoreQueryFilters
ﬂﬂ 
(
ﬂﬂ  
)
ﬂﬂ  !
.
‡‡ 
AsNoTracking
‡‡ 
(
‡‡ 
)
‡‡ 
.
·· 
Where
·· 
(
·· 
m
·· 
=>
·· 
m
·· 
.
·· 
TenantId
·· "
==
··# %
tenantId
··& .
)
··. /
.
‚‚ 
ToListAsync
‚‚ 
(
‚‚ 
cancellationToken
‚‚ *
)
‚‚* +
;
‚‚+ ,
var
‰‰ 
pageRows
‰‰ 
=
‰‰ 
await
‰‰ 
_db
‰‰  
.
‰‰  !
TenantPages
‰‰! ,
.
ÂÂ  
IgnoreQueryFilters
ÂÂ 
(
ÂÂ  
)
ÂÂ  !
.
ÊÊ 
AsNoTracking
ÊÊ 
(
ÊÊ 
)
ÊÊ 
.
ÁÁ 
Where
ÁÁ 
(
ÁÁ 
p
ÁÁ 
=>
ÁÁ 
p
ÁÁ 
.
ÁÁ 
TenantId
ÁÁ "
==
ÁÁ# %
tenantId
ÁÁ& .
)
ÁÁ. /
.
ËË 
ToListAsync
ËË 
(
ËË 
cancellationToken
ËË *
)
ËË* +
;
ËË+ ,
var
ÍÍ 
enabledModules
ÍÍ 
=
ÍÍ 

moduleRows
ÍÍ '
.
ÎÎ 
Where
ÎÎ 
(
ÎÎ 
m
ÎÎ 
=>
ÎÎ 
m
ÎÎ 
.
ÎÎ 
	IsEnabled
ÎÎ #
)
ÎÎ# $
.
ÏÏ 
Select
ÏÏ 
(
ÏÏ 
m
ÏÏ 
=>
ÏÏ 
m
ÏÏ 
.
ÏÏ 
	ModuleKey
ÏÏ $
)
ÏÏ$ %
.
ÌÌ 
	ToHashSet
ÌÌ 
(
ÌÌ 
StringComparer
ÌÌ %
.
ÌÌ% &
OrdinalIgnoreCase
ÌÌ& 7
)
ÌÌ7 8
;
ÌÌ8 9
var
ÔÔ 
enabledPages
ÔÔ 
=
ÔÔ 
pageRows
ÔÔ #
.
 
Where
 
(
 
p
 
=>
 
p
 
.
 
	IsEnabled
 #
&&
$ &
enabledModules
' 5
.
5 6
Contains
6 >
(
> ?
p
? @
.
@ A
	ModuleKey
A J
)
J K
)
K L
.
ÒÒ 
Select
ÒÒ 
(
ÒÒ 
p
ÒÒ 
=>
ÒÒ 
p
ÒÒ 
.
ÒÒ 
PageKey
ÒÒ "
)
ÒÒ" #
.
ÚÚ 
	ToHashSet
ÚÚ 
(
ÚÚ 
StringComparer
ÚÚ %
.
ÚÚ% &
OrdinalIgnoreCase
ÚÚ& 7
)
ÚÚ7 8
;
ÚÚ8 9
var
ÙÙ 
roleIds
ÙÙ 
=
ÙÙ 
await
ÙÙ 
_db
ÙÙ 
.
ÙÙ  
	UserRoles
ÙÙ  )
.
ıı  
IgnoreQueryFilters
ıı 
(
ıı  
)
ıı  !
.
ˆˆ 
AsNoTracking
ˆˆ 
(
ˆˆ 
)
ˆˆ 
.
˜˜ 
Where
˜˜ 
(
˜˜ 
r
˜˜ 
=>
˜˜ 
r
˜˜ 
.
˜˜ 
UserId
˜˜  
==
˜˜! #
userId
˜˜$ *
)
˜˜* +
.
¯¯ 
Select
¯¯ 
(
¯¯ 
r
¯¯ 
=>
¯¯ 
r
¯¯ 
.
¯¯ 
RoleId
¯¯ !
)
¯¯! "
.
˘˘ 
ToListAsync
˘˘ 
(
˘˘ 
cancellationToken
˘˘ *
)
˘˘* +
;
˘˘+ ,
var
˚˚ 
roles
˚˚ 
=
˚˚ 
await
˚˚ 
_db
˚˚ 
.
˚˚ 
Roles
˚˚ #
.
¸¸  
IgnoreQueryFilters
¸¸ 
(
¸¸  
)
¸¸  !
.
˝˝ 
AsNoTracking
˝˝ 
(
˝˝ 
)
˝˝ 
.
˛˛ 
Where
˛˛ 
(
˛˛ 
r
˛˛ 
=>
˛˛ 
roleIds
˛˛ 
.
˛˛  
Contains
˛˛  (
(
˛˛( )
r
˛˛) *
.
˛˛* +
Id
˛˛+ -
)
˛˛- .
&&
˛˛/ 1
!
˛˛2 3
r
˛˛3 4
.
˛˛4 5
	IsDeleted
˛˛5 >
)
˛˛> ?
.
ˇˇ 
ToListAsync
ˇˇ 
(
ˇˇ 
cancellationToken
ˇˇ *
)
ˇˇ* +
;
ˇˇ+ ,
var
ÅÅ 
isTenantAdmin
ÅÅ 
=
ÅÅ 
roles
ÅÅ !
.
ÅÅ! "
Any
ÅÅ" %
(
ÅÅ% &
r
ÅÅ& '
=>
ÅÅ( *
string
ÇÇ 
.
ÇÇ 
Equals
ÇÇ 
(
ÇÇ 
r
ÇÇ 
.
ÇÇ 
Name
ÇÇ  
,
ÇÇ  !
SystemRoleNames
ÇÇ" 1
.
ÇÇ1 2
TenantAdmin
ÇÇ2 =
,
ÇÇ= >
StringComparison
ÇÇ? O
.
ÇÇO P
OrdinalIgnoreCase
ÇÇP a
)
ÇÇa b
)
ÇÇb c
;
ÇÇc d
var
ÑÑ 
rolePermissions
ÑÑ 
=
ÑÑ 
await
ÑÑ #
_db
ÑÑ$ '
.
ÑÑ' (
RolePermissions
ÑÑ( 7
.
ÖÖ  
IgnoreQueryFilters
ÖÖ 
(
ÖÖ  
)
ÖÖ  !
.
ÜÜ 
AsNoTracking
ÜÜ 
(
ÜÜ 
)
ÜÜ 
.
áá 
Where
áá 
(
áá 
p
áá 
=>
áá 
roleIds
áá 
.
áá  
Contains
áá  (
(
áá( )
p
áá) *
.
áá* +
RoleId
áá+ 1
)
áá1 2
)
áá2 3
.
àà 
ToListAsync
àà 
(
àà 
cancellationToken
àà *
)
àà* +
;
àà+ ,
var
ää 
	inherited
ää 
=
ää 
rolePermissions
ää '
.
ãã 
GroupBy
ãã 
(
ãã 
p
ãã 
=>
ãã 
p
ãã 
.
ãã 
PageKey
ãã #
,
ãã# $
StringComparer
ãã% 3
.
ãã3 4
OrdinalIgnoreCase
ãã4 E
)
ããE F
.
åå 
ToDictionary
åå 
(
åå 
g
çç 
=>
çç 
g
çç 
.
çç 
Key
çç 
,
çç 
g
éé 
=>
éé 
g
éé 
.
éé 
	Aggregate
éé  
(
éé  !

CrudAction
éé! +
.
éé+ ,
None
éé, 0
,
éé0 1
(
éé2 3
acc
éé3 6
,
éé6 7
p
éé8 9
)
éé9 :
=>
éé; =
acc
éé> A
|
ééB C
p
ééD E
.
ééE F
ToCrudAction
ééF R
(
ééR S
)
ééS T
)
ééT U
,
ééU V
StringComparer
èè 
.
èè 
OrdinalIgnoreCase
èè 0
)
èè0 1
;
èè1 2
var
ëë 
directPermissions
ëë 
=
ëë 
await
ëë  %
_db
ëë& )
.
ëë) *
UserPermissions
ëë* 9
.
íí  
IgnoreQueryFilters
íí 
(
íí  
)
íí  !
.
ìì 
AsNoTracking
ìì 
(
ìì 
)
ìì 
.
îî 
Where
îî 
(
îî 
p
îî 
=>
îî 
p
îî 
.
îî 
UserId
îî  
==
îî! #
userId
îî$ *
)
îî* +
.
ïï 
ToListAsync
ïï 
(
ïï 
cancellationToken
ïï *
)
ïï* +
;
ïï+ ,
var
óó 
direct
óó 
=
óó 
directPermissions
óó &
.
òò 
GroupBy
òò 
(
òò 
p
òò 
=>
òò 
p
òò 
.
òò 
PageKey
òò #
,
òò# $
StringComparer
òò% 3
.
òò3 4
OrdinalIgnoreCase
òò4 E
)
òòE F
.
ôô 
ToDictionary
ôô 
(
ôô 
g
öö 
=>
öö 
g
öö 
.
öö 
Key
öö 
,
öö 
g
õõ 
=>
õõ 
g
õõ 
.
õõ 
	Aggregate
õõ  
(
õõ  !

CrudAction
õõ! +
.
õõ+ ,
None
õõ, 0
,
õõ0 1
(
õõ2 3
acc
õõ3 6
,
õõ6 7
p
õõ8 9
)
õõ9 :
=>
õõ; =
acc
õõ> A
|
õõB C
p
õõD E
.
õõE F
ToCrudAction
õõF R
(
õõR S
)
õõS T
)
õõT U
,
õõU V
StringComparer
úú 
.
úú 
OrdinalIgnoreCase
úú 0
)
úú0 1
;
úú1 2
var
ûû 
snapshot
ûû 
=
ûû 
await
ûû 
_permissions
ûû )
.
ûû) *
GetSnapshotAsync
ûû* :
(
ûû: ;
userId
ûû; A
,
ûûA B
cancellationToken
ûûC T
)
ûûT U
;
ûûU V
var
üü 
rows
üü 
=
üü 
new
üü 
List
üü 
<
üü 
PermissionRowDto
üü ,
>
üü, -
(
üü- .
)
üü. /
;
üü/ 0
foreach
°° 
(
°° 
var
°° 
module
°° 
in
°° 
ModuleCatalog
°° ,
.
°°, -
TenantModules
°°- :
)
°°: ;
{
¢¢ 	
if
££ 
(
££ 
!
££ 
enabledModules
££ 
.
££  
Contains
££  (
(
££( )
module
££) /
.
££/ 0
Key
££0 3
)
££3 4
)
££4 5
{
§§ 
continue
•• 
;
•• 
}
¶¶ 
foreach
®® 
(
®® 
var
®® 
page
®® 
in
®®  
module
®®! '
.
®®' (
Pages
®®( -
)
®®- .
{
©© 
if
™™ 
(
™™ 
!
™™ 
enabledPages
™™ !
.
™™! "
Contains
™™" *
(
™™* +
page
™™+ /
.
™™/ 0
Key
™™0 3
)
™™3 4
)
™™4 5
{
´´ 
continue
¨¨ 
;
¨¨ 
}
≠≠ 
rows
ØØ 
.
ØØ 
Add
ØØ 
(
ØØ 
new
ØØ 
PermissionRowDto
ØØ -
(
ØØ- .
module
∞∞ 
.
∞∞ 
Key
∞∞ 
,
∞∞ 
module
±± 
.
±± 
Name
±± 
,
±±  
page
≤≤ 
.
≤≤ 
Key
≤≤ 
,
≤≤ 
page
≥≥ 
.
≥≥ 
Name
≥≥ 
,
≥≥ 
CrudPermission
¥¥ "
.
¥¥" #
From
¥¥# '
(
¥¥' (
direct
¥¥( .
.
¥¥. /
GetValueOrDefault
¥¥/ @
(
¥¥@ A
page
¥¥A E
.
¥¥E F
Key
¥¥F I
)
¥¥I J
)
¥¥J K
,
¥¥K L
CrudPermission
µµ "
.
µµ" #
From
µµ# '
(
µµ' (
	inherited
µµ( 1
.
µµ1 2
GetValueOrDefault
µµ2 C
(
µµC D
page
µµD H
.
µµH I
Key
µµI L
)
µµL M
)
µµM N
,
µµN O
CrudPermission
∂∂ "
.
∂∂" #
From
∂∂# '
(
∂∂' (
snapshot
∂∂( 0
.
∂∂0 1
PermissionFor
∂∂1 >
(
∂∂> ?
page
∂∂? C
.
∂∂C D
Key
∂∂D G
)
∂∂G H
)
∂∂H I
)
∂∂I J
)
∂∂J K
;
∂∂K L
}
∑∑ 
}
∏∏ 	
return
∫∫ 
new
∫∫ !
PermissionMatrixDto
∫∫ &
(
∫∫& '
user
ªª 
.
ªª 
Id
ªª 
,
ªª 
user
ºº 
.
ºº 
DisplayName
ºº 
,
ºº 
user
ΩΩ 
.
ΩΩ 
Email
ΩΩ 
,
ΩΩ 
isTenantAdmin
ææ 
,
ææ 
rows
øø 
)
øø 
;
øø 
}
¿¿ 
public
¬¬ 

async
¬¬ 
Task
¬¬ &
SaveUserPermissionsAsync
¬¬ .
(
¬¬. /
Guid
√√ 
actorId
√√ 
,
√√ (
SaveUserPermissionsRequest
ƒƒ "
request
ƒƒ# *
,
ƒƒ* +
CancellationToken
≈≈ 
cancellationToken
≈≈ +
=
≈≈, -
default
≈≈. 5
)
≈≈5 6
{
∆∆ 
var
«« 
actor
«« 
=
«« 
await
«« 
_db
«« 
.
«« 
Users
«« #
.
»»  
IgnoreQueryFilters
»» 
(
»»  
)
»»  !
.
…… 
AsNoTracking
…… 
(
…… 
)
…… 
.
   !
FirstOrDefaultAsync
    
(
    !
u
  ! "
=>
  # %
u
  & '
.
  ' (
Id
  ( *
==
  + -
actorId
  . 5
&&
  6 8
!
  9 :
u
  : ;
.
  ; <
	IsDeleted
  < E
,
  E F
cancellationToken
  G X
)
  X Y
??
ÀÀ 
throw
ÀÀ 
new
ÀÀ  
ForbiddenException
ÀÀ +
(
ÀÀ+ ,
)
ÀÀ, -
;
ÀÀ- .
var
ÕÕ 
user
ÕÕ 
=
ÕÕ 
await
ÕÕ 
_db
ÕÕ 
.
ÕÕ 
Users
ÕÕ "
.
ŒŒ  
IgnoreQueryFilters
ŒŒ 
(
ŒŒ  
)
ŒŒ  !
.
œœ !
FirstOrDefaultAsync
œœ  
(
œœ  !
u
œœ! "
=>
œœ# %
u
œœ& '
.
œœ' (
Id
œœ( *
==
œœ+ -
request
œœ. 5
.
œœ5 6
UserId
œœ6 <
&&
œœ= ?
!
œœ@ A
u
œœA B
.
œœB C
	IsDeleted
œœC L
,
œœL M
cancellationToken
œœN _
)
œœ_ `
??
–– 
throw
–– 
new
–– 
NotFoundException
–– *
(
––* +
nameof
––+ 1
(
––1 2
AppUser
––2 9
)
––9 :
,
––: ;
request
––< C
.
––C D
UserId
––D J
)
––J K
;
––K L
if
““ 

(
““ 
user
““ 
.
““ 
IsHost
““ 
||
““ 
user
““ 
.
““  
TenantId
““  (
is
““) +
null
““, 0
)
““0 1
{
”” 	
throw
‘‘ 
new
‘‘  
ForbiddenException
‘‘ (
(
‘‘( )
$str
‘‘) X
)
‘‘X Y
;
‘‘Y Z
}
’’ 	
if
◊◊ 

(
◊◊ 
!
◊◊ 
actor
◊◊ 
.
◊◊ 
IsHost
◊◊ 
&&
◊◊ 
actor
◊◊ "
.
◊◊" #
TenantId
◊◊# +
!=
◊◊, .
user
◊◊/ 3
.
◊◊3 4
TenantId
◊◊4 <
)
◊◊< =
{
ÿÿ 	
throw
ŸŸ 
new
ŸŸ  
ForbiddenException
ŸŸ (
(
ŸŸ( )
$str
ŸŸ) X
)
ŸŸX Y
;
ŸŸY Z
}
⁄⁄ 	
var
‹‹ 
tenantId
‹‹ 
=
‹‹ 
user
‹‹ 
.
‹‹ 
TenantId
‹‹ $
.
‹‹$ %
Value
‹‹% *
;
‹‹* +
var
ﬁﬁ 
enabledPages
ﬁﬁ 
=
ﬁﬁ 
await
ﬁﬁ  
_db
ﬁﬁ! $
.
ﬁﬁ$ %
TenantPages
ﬁﬁ% 0
.
ﬂﬂ  
IgnoreQueryFilters
ﬂﬂ 
(
ﬂﬂ  
)
ﬂﬂ  !
.
‡‡ 
AsNoTracking
‡‡ 
(
‡‡ 
)
‡‡ 
.
·· 
Where
·· 
(
·· 
p
·· 
=>
·· 
p
·· 
.
·· 
TenantId
·· "
==
··# %
tenantId
··& .
&&
··/ 1
p
··2 3
.
··3 4
	IsEnabled
··4 =
)
··= >
.
‚‚ 
Select
‚‚ 
(
‚‚ 
p
‚‚ 
=>
‚‚ 
p
‚‚ 
.
‚‚ 
PageKey
‚‚ "
)
‚‚" #
.
„„ 
ToListAsync
„„ 
(
„„ 
cancellationToken
„„ *
)
„„* +
;
„„+ ,
var
ÂÂ 
allowedPages
ÂÂ 
=
ÂÂ 
ModuleCatalog
ÂÂ (
.
ÂÂ( )
TenantPages
ÂÂ) 4
.
ÊÊ 
Where
ÊÊ 
(
ÊÊ 
p
ÊÊ 
=>
ÊÊ 
enabledPages
ÊÊ $
.
ÊÊ$ %
Contains
ÊÊ% -
(
ÊÊ- .
p
ÊÊ. /
.
ÊÊ/ 0
Key
ÊÊ0 3
,
ÊÊ3 4
StringComparer
ÊÊ5 C
.
ÊÊC D
OrdinalIgnoreCase
ÊÊD U
)
ÊÊU V
)
ÊÊV W
.
ÁÁ 
Select
ÁÁ 
(
ÁÁ 
p
ÁÁ 
=>
ÁÁ 
p
ÁÁ 
.
ÁÁ 
Key
ÁÁ 
)
ÁÁ 
.
ËË 
	ToHashSet
ËË 
(
ËË 
StringComparer
ËË %
.
ËË% &
OrdinalIgnoreCase
ËË& 7
)
ËË7 8
;
ËË8 9
foreach
ÍÍ 
(
ÍÍ 
var
ÍÍ 
row
ÍÍ 
in
ÍÍ 
request
ÍÍ #
.
ÍÍ# $
Rows
ÍÍ$ (
)
ÍÍ( )
{
ÎÎ 	
if
ÏÏ 
(
ÏÏ 
!
ÏÏ 
allowedPages
ÏÏ 
.
ÏÏ 
Contains
ÏÏ &
(
ÏÏ& '
row
ÏÏ' *
.
ÏÏ* +
PageKey
ÏÏ+ 2
)
ÏÏ2 3
)
ÏÏ3 4
{
ÌÌ 
throw
ÓÓ 
new
ÓÓ $
ValidationAppException
ÓÓ 0
(
ÓÓ0 1
$"
ÔÔ 
$str
ÔÔ 
{
ÔÔ 
row
ÔÔ  
.
ÔÔ  !
PageKey
ÔÔ! (
}
ÔÔ( )
$str
ÔÔ) k
"
ÔÔk l
)
ÔÔl m
;
ÔÔm n
}
 
}
ÒÒ 	
var
ÛÛ 
existing
ÛÛ 
=
ÛÛ 
await
ÛÛ 
_db
ÛÛ  
.
ÛÛ  !
UserPermissions
ÛÛ! 0
.
ÙÙ  
IgnoreQueryFilters
ÙÙ 
(
ÙÙ  
)
ÙÙ  !
.
ıı 
Where
ıı 
(
ıı 
p
ıı 
=>
ıı 
p
ıı 
.
ıı 
UserId
ıı  
==
ıı! #
user
ıı$ (
.
ıı( )
Id
ıı) +
)
ıı+ ,
.
ˆˆ 
ToDictionaryAsync
ˆˆ 
(
ˆˆ 
p
ˆˆ  
=>
ˆˆ! #
p
ˆˆ$ %
.
ˆˆ% &
PageKey
ˆˆ& -
,
ˆˆ- .
StringComparer
ˆˆ/ =
.
ˆˆ= >
OrdinalIgnoreCase
ˆˆ> O
,
ˆˆO P
cancellationToken
ˆˆQ b
)
ˆˆb c
;
ˆˆc d
foreach
¯¯ 
(
¯¯ 
var
¯¯ 
row
¯¯ 
in
¯¯ 
request
¯¯ #
.
¯¯# $
Rows
¯¯$ (
)
¯¯( )
{
˘˘ 	
if
˙˙ 
(
˙˙ 
!
˙˙ 
existing
˙˙ 
.
˙˙ 
TryGetValue
˙˙ %
(
˙˙% &
row
˙˙& )
.
˙˙) *
PageKey
˙˙* 1
,
˙˙1 2
out
˙˙3 6
var
˙˙7 :

permission
˙˙; E
)
˙˙E F
)
˙˙F G
{
˚˚ 

permission
¸¸ 
=
¸¸ 
new
¸¸  
UserPermission
¸¸! /
{
˝˝ 
TenantId
˛˛ 
=
˛˛ 
tenantId
˛˛ '
,
˛˛' (
UserId
ˇˇ 
=
ˇˇ 
user
ˇˇ !
.
ˇˇ! "
Id
ˇˇ" $
,
ˇˇ$ %
PageKey
ÄÄ 
=
ÄÄ 
row
ÄÄ !
.
ÄÄ! "
PageKey
ÄÄ" )
}
ÅÅ 
;
ÅÅ 
_db
ÇÇ 
.
ÇÇ 
UserPermissions
ÇÇ #
.
ÇÇ# $
Add
ÇÇ$ '
(
ÇÇ' (

permission
ÇÇ( 2
)
ÇÇ2 3
;
ÇÇ3 4
}
ÉÉ 

permission
ÖÖ 
.
ÖÖ 
	CanCreate
ÖÖ  
=
ÖÖ! "
row
ÖÖ# &
.
ÖÖ& '
	CanCreate
ÖÖ' 0
;
ÖÖ0 1

permission
ÜÜ 
.
ÜÜ 
CanRead
ÜÜ 
=
ÜÜ  
row
ÜÜ! $
.
ÜÜ$ %
CanRead
ÜÜ% ,
;
ÜÜ, -

permission
áá 
.
áá 
	CanUpdate
áá  
=
áá! "
row
áá# &
.
áá& '
	CanUpdate
áá' 0
;
áá0 1

permission
àà 
.
àà 
	CanDelete
àà  
=
àà! "
row
àà# &
.
àà& '
	CanDelete
àà' 0
;
àà0 1
}
ââ 	
await
ãã 
_audit
ãã 
.
ãã 
LogAsync
ãã 
(
ãã 
actorId
ãã %
,
ãã% &
tenantId
ãã' /
,
ãã/ 0
$str
ãã1 I
,
ããI J
nameof
ããK Q
(
ããQ R
UserPermission
ããR `
)
ãã` a
,
ããa b
user
ããc g
.
ããg h
Id
ããh j
.
ããj k
ToString
ããk s
(
ããs t
)
ããt u
,
ããu v
$"
åå 
{
åå 
request
åå 
.
åå 
Rows
åå 
.
åå 
Count
åå !
}
åå! "
$str
åå" 5
"
åå5 6
,
åå6 7
cancellationToken
åå8 I
)
ååI J
;
ååJ K
await
éé 
_db
éé 
.
éé 
SaveChangesAsync
éé "
(
éé" #
cancellationToken
éé# 4
)
éé4 5
;
éé5 6
}
èè 
}êê ˚”
pC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Administration\Services\TenantManagementService.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Administration  .
.. /
Services/ 7
;7 8
public 
sealed 
class #
TenantManagementService +
:, -$
ITenantManagementService. F
{ 
private 
readonly !
IApplicationDbContext *
_db+ .
;. /
private 
readonly 
IPasswordHasher $
_passwordHasher% 4
;4 5
private 
readonly 
IAuditService "
_audit# )
;) *
private 
readonly 
IDateTimeProvider &
_clock' -
;- .
public 
#
TenantManagementService "
(" #!
IApplicationDbContext 
db  
,  !
IPasswordHasher 
passwordHasher &
,& '
IAuditService 
audit 
, 
IDateTimeProvider 
clock 
)  
{ 
_db 
= 
db 
; 
_passwordHasher 
= 
passwordHasher (
;( )
_audit 
= 
audit 
; 
_clock 
= 
clock 
; 
} 
public!! 

async!! 
Task!! 
<!! 
IReadOnlyList!! #
<!!# $
	TenantDto!!$ -
>!!- .
>!!. /
GetAllAsync!!0 ;
(!!; <
CancellationToken!!< M
cancellationToken!!N _
=!!` a
default!!b i
)!!i j
{"" 
var## 
tenants## 
=## 
await## 
_db## 
.##  
Tenants##  '
.$$ 
IgnoreQueryFilters$$ 
($$  
)$$  !
.%% 
AsNoTracking%% 
(%% 
)%% 
.&& 
Where&& 
(&& 
t&& 
=>&& 
!&& 
t&& 
.&& 
	IsDeleted&& $
)&&$ %
.'' 
OrderBy'' 
('' 
t'' 
=>'' 
t'' 
.'' 
Name''  
)''  !
.(( 
ToListAsync(( 
((( 
cancellationToken(( *
)((* +
;((+ ,
var** 
counts** 
=** 
await** 
_db** 
.** 
Users** $
.++ 
IgnoreQueryFilters++ 
(++  
)++  !
.,, 
AsNoTracking,, 
(,, 
),, 
.-- 
Where-- 
(-- 
u-- 
=>-- 
!-- 
u-- 
.-- 
	IsDeleted-- $
&&--% '
u--( )
.--) *
TenantId--* 2
!=--3 5
null--6 :
)--: ;
... 
GroupBy.. 
(.. 
u.. 
=>.. 
u.. 
... 
TenantId.. $
!..$ %
...% &
Value..& +
)..+ ,
.// 
Select// 
(// 
g// 
=>// 
new// 
{// 
TenantId// '
=//( )
g//* +
.//+ ,
Key//, /
,/// 0
Count//1 6
=//7 8
g//9 :
.//: ;
Count//; @
(//@ A
)//A B
}//C D
)//D E
.00 
ToDictionaryAsync00 
(00 
x00  
=>00! #
x00$ %
.00% &
TenantId00& .
,00. /
x000 1
=>002 4
x005 6
.006 7
Count007 <
,00< =
cancellationToken00> O
)00O P
;00P Q
return22 
tenants22 
.33 
Select33 
(33 
t33 
=>33 
t33 
.33 
ToDto33  
(33  !
counts33! '
.33' (
GetValueOrDefault33( 9
(339 :
t33: ;
.33; <
Id33< >
)33> ?
)33? @
)33@ A
.44 
ToList44 
(44 
)44 
;44 
}55 
public77 

async77 
Task77 
<77 
	TenantDto77 
?77  
>77  !
GetAsync77" *
(77* +
Guid77+ /
tenantId770 8
,778 9
CancellationToken77: K
cancellationToken77L ]
=77^ _
default77` g
)77g h
{88 
var99 
tenant99 
=99 
await99 
_db99 
.99 
Tenants99 &
.:: 
IgnoreQueryFilters:: 
(::  
)::  !
.;; 
AsNoTracking;; 
(;; 
);; 
.<< 
FirstOrDefaultAsync<<  
(<<  !
t<<! "
=><<# %
t<<& '
.<<' (
Id<<( *
==<<+ -
tenantId<<. 6
&&<<7 9
!<<: ;
t<<; <
.<<< =
	IsDeleted<<= F
,<<F G
cancellationToken<<H Y
)<<Y Z
;<<Z [
if>> 

(>> 
tenant>> 
is>> 
null>> 
)>> 
{?? 	
return@@ 
null@@ 
;@@ 
}AA 	
varCC 
	userCountCC 
=CC 
awaitCC 
_dbCC !
.CC! "
UsersCC" '
.DD 
IgnoreQueryFiltersDD 
(DD  
)DD  !
.EE 

CountAsyncEE 
(EE 
uEE 
=>EE 
uEE 
.EE 
TenantIdEE '
==EE( *
tenantIdEE+ 3
&&EE4 6
!EE7 8
uEE8 9
.EE9 :
	IsDeletedEE: C
,EEC D
cancellationTokenEEE V
)EEV W
;EEW X
returnGG 
tenantGG 
.GG 
ToDtoGG 
(GG 
	userCountGG %
)GG% &
;GG& '
}HH 
publicJJ 

asyncJJ 
TaskJJ 
<JJ 
	TenantDtoJJ 
>JJ  
CreateAsyncJJ! ,
(JJ, -
CreateTenantRequestKK 
requestKK #
,KK# $
GuidLL 
actorIdLL 
,LL 
CancellationTokenMM 
cancellationTokenMM +
=MM, -
defaultMM. 5
)MM5 6
{NN 
varOO 
slugOO 
=OO 
requestOO 
.OO 
SlugOO 
.OO  
ToSlugOO  &
(OO& '
)OO' (
;OO( )
ifPP 

(PP 
stringPP 
.PP 
IsNullOrWhiteSpacePP %
(PP% &
slugPP& *
)PP* +
)PP+ ,
{QQ 	
throwRR 
newRR "
ValidationAppExceptionRR ,
(RR, -
$strRR- G
)RRG H
;RRH I
}SS 	
varUU 

slugExistsUU 
=UU 
awaitUU 
_dbUU "
.UU" #
TenantsUU# *
.VV 
IgnoreQueryFiltersVV 
(VV  
)VV  !
.WW 
AnyAsyncWW 
(WW 
tWW 
=>WW 
tWW 
.WW 
SlugWW !
==WW" $
slugWW% )
&&WW* ,
!WW- .
tWW. /
.WW/ 0
	IsDeletedWW0 9
,WW9 :
cancellationTokenWW; L
)WWL M
;WWM N
ifYY 

(YY 

slugExistsYY 
)YY 
{ZZ 	
throw[[ 
new[[ "
ValidationAppException[[ ,
([[, -
$"[[- /
$str[[/ <
{[[< =
slug[[= A
}[[A B
$str[[B V
"[[V W
)[[W X
;[[X Y
}\\ 	
var^^ 
email^^ 
=^^ 
request^^ 
.^^ 

AdminEmail^^ &
.^^& '
NormalizeEmail^^' 5
(^^5 6
)^^6 7
;^^7 8
var__ 
hostEmailConflict__ 
=__ 
await__  %
_db__& )
.__) *
Users__* /
.`` 
IgnoreQueryFilters`` 
(``  
)``  !
.aa 
AnyAsyncaa 
(aa 
uaa 
=>aa 
uaa 
.aa 
NormalizedEmailaa ,
==aa- /
emailaa0 5
&&aa6 8
uaa9 :
.aa: ;
TenantIdaa; C
==aaD F
nullaaG K
&&aaL N
!aaO P
uaaP Q
.aaQ R
	IsDeletedaaR [
,aa[ \
cancellationTokenaa] n
)aan o
;aao p
ifcc 

(cc 
hostEmailConflictcc 
)cc 
{dd 	
throwee 
newee "
ValidationAppExceptionee ,
(ee, -
$stree- Z
)eeZ [
;ee[ \
}ff 	
varhh 
nowhh 
=hh 
_clockhh 
.hh 
UtcNowhh 
;hh  
varii 
tenantii 
=ii 
newii 
Tenantii 
{jj 	
Namekk 
=kk 
requestkk 
.kk 
Namekk 
.kk  
Trimkk  $
(kk$ %
)kk% &
,kk& '
Slugll 
=ll 
slugll 
,ll 
Planmm 
=mm 
requestmm 
.mm 
Planmm 
,mm  
IsActivenn 
=nn 
truenn 
}oo 	
;oo	 

varqq 
selectedModulesqq 
=qq 
newqq !
HashSetqq" )
<qq) *
stringqq* 0
>qq0 1
(qq1 2
requestrr 
.rr 
EnabledModulesrr "
.rr" #
Whererr# (
(rr( )
	moduleKeyrr) 2
=>rr3 5
ModuleCatalogrr6 C
.rrC D
TenantModulesrrD Q
.rrQ R
AnyrrR U
(rrU V
mrrV W
=>rrX Z
stringss 
.ss 
Equalsss 
(ss 
mss 
.ss  
Keyss  #
,ss# $
	moduleKeyss% .
,ss. /
StringComparisonss0 @
.ss@ A
OrdinalIgnoreCasessA R
)ssR S
)ssS T
)ssT U
,ssU V
StringComparertt 
.tt 
OrdinalIgnoreCasett ,
)tt, -
;tt- .
foreachvv 
(vv 
varvv 
modulevv 
invv 
ModuleCatalogvv ,
.vv, -
TenantModulesvv- :
)vv: ;
{ww 	
varxx 
enabledxx 
=xx 
selectedModulesxx )
.xx) *
Containsxx* 2
(xx2 3
modulexx3 9
.xx9 :
Keyxx: =
)xx= >
;xx> ?
tenantyy 
.yy 
Modulesyy 
.yy 
Addyy 
(yy 
newyy "
TenantModuleyy# /
{zz 
TenantId{{ 
={{ 
tenant{{ !
.{{! "
Id{{" $
,{{$ %
	ModuleKey|| 
=|| 
module|| "
.||" #
Key||# &
,||& '
	IsEnabled}} 
=}} 
enabled}} #
,}}# $
EnabledAtUtc~~ 
=~~ 
enabled~~ &
?~~' (
now~~) ,
:~~- .
null~~/ 3
} 
) 
; 
foreach
ÅÅ 
(
ÅÅ 
var
ÅÅ 
page
ÅÅ 
in
ÅÅ  
module
ÅÅ! '
.
ÅÅ' (
Pages
ÅÅ( -
)
ÅÅ- .
{
ÇÇ 
tenant
ÉÉ 
.
ÉÉ 
Pages
ÉÉ 
.
ÉÉ 
Add
ÉÉ  
(
ÉÉ  !
new
ÉÉ! $

TenantPage
ÉÉ% /
{
ÑÑ 
TenantId
ÖÖ 
=
ÖÖ 
tenant
ÖÖ %
.
ÖÖ% &
Id
ÖÖ& (
,
ÖÖ( )
	ModuleKey
ÜÜ 
=
ÜÜ 
module
ÜÜ  &
.
ÜÜ& '
Key
ÜÜ' *
,
ÜÜ* +
PageKey
áá 
=
áá 
page
áá "
.
áá" #
Key
áá# &
,
áá& '
	IsEnabled
àà 
=
àà 
enabled
àà  '
,
àà' (
EnabledAtUtc
ââ  
=
ââ! "
enabled
ââ# *
?
ââ+ ,
now
ââ- 0
:
ââ1 2
null
ââ3 7
}
ää 
)
ää 
;
ää 
}
ãã 
}
åå 	
var
éé 
	adminRole
éé 
=
éé 
new
éé 
AppRole
éé #
{
èè 	
TenantId
êê 
=
êê 
tenant
êê 
.
êê 
Id
êê  
,
êê  !
Name
ëë 
=
ëë 
SystemRoleNames
ëë "
.
ëë" #
TenantAdmin
ëë# .
,
ëë. /
NormalizedName
íí 
=
íí 
SystemRoleNames
íí ,
.
íí, -
TenantAdmin
íí- 8
.
íí8 9
ToUpperInvariant
íí9 I
(
ííI J
)
ííJ K
,
ííK L
Description
ìì 
=
ìì 
$str
ìì [
,
ìì[ \
IsSystem
îî 
=
îî 
true
îî 
}
ïï 	
;
ïï	 

var
óó 
userRole
óó 
=
óó 
new
óó 
AppRole
óó "
{
òò 	
TenantId
ôô 
=
ôô 
tenant
ôô 
.
ôô 
Id
ôô  
,
ôô  !
Name
öö 
=
öö 
SystemRoleNames
öö "
.
öö" #

TenantUser
öö# -
,
öö- .
NormalizedName
õõ 
=
õõ 
SystemRoleNames
õõ ,
.
õõ, -

TenantUser
õõ- 7
.
õõ7 8
ToUpperInvariant
õõ8 H
(
õõH I
)
õõI J
,
õõJ K
Description
úú 
=
úú 
$str
úú S
,
úúS T
IsSystem
ùù 
=
ùù 
true
ùù 
}
ûû 	
;
ûû	 

var
†† 
admin
†† 
=
†† 
new
†† 
AppUser
†† 
{
°° 	
TenantId
¢¢ 
=
¢¢ 
tenant
¢¢ 
.
¢¢ 
Id
¢¢  
,
¢¢  !
Email
££ 
=
££ 
request
££ 
.
££ 

AdminEmail
££ &
.
££& '
Trim
££' +
(
££+ ,
)
££, -
,
££- .
NormalizedEmail
§§ 
=
§§ 
email
§§ #
,
§§# $
DisplayName
•• 
=
•• 
request
•• !
.
••! "
AdminDisplayName
••" 2
.
••2 3
Trim
••3 7
(
••7 8
)
••8 9
,
••9 :
PasswordHash
¶¶ 
=
¶¶ 
_passwordHasher
¶¶ *
.
¶¶* +
Hash
¶¶+ /
(
¶¶/ 0
request
¶¶0 7
.
¶¶7 8
AdminPassword
¶¶8 E
)
¶¶E F
,
¶¶F G
IsHost
ßß 
=
ßß 
false
ßß 
,
ßß 
IsActive
®® 
=
®® 
true
®® 
}
©© 	
;
©©	 

_db
´´ 
.
´´ 
Tenants
´´ 
.
´´ 
Add
´´ 
(
´´ 
tenant
´´ 
)
´´ 
;
´´  
_db
¨¨ 
.
¨¨ 
Roles
¨¨ 
.
¨¨ 
AddRange
¨¨ 
(
¨¨ 
	adminRole
¨¨ $
,
¨¨$ %
userRole
¨¨& .
)
¨¨. /
;
¨¨/ 0
_db
≠≠ 
.
≠≠ 
Users
≠≠ 
.
≠≠ 
Add
≠≠ 
(
≠≠ 
admin
≠≠ 
)
≠≠ 
;
≠≠ 
_db
ÆÆ 
.
ÆÆ 
	UserRoles
ÆÆ 
.
ÆÆ 
Add
ÆÆ 
(
ÆÆ 
new
ÆÆ 
UserRole
ÆÆ &
{
ØØ 	
UserId
∞∞ 
=
∞∞ 
admin
∞∞ 
.
∞∞ 
Id
∞∞ 
,
∞∞ 
RoleId
±± 
=
±± 
	adminRole
±± 
.
±± 
Id
±± !
,
±±! "
TenantId
≤≤ 
=
≤≤ 
tenant
≤≤ 
.
≤≤ 
Id
≤≤  
}
≥≥ 	
)
≥≥	 

;
≥≥
 
await
µµ 
_audit
µµ 
.
µµ 
LogAsync
µµ 
(
µµ 
actorId
µµ %
,
µµ% &
tenant
µµ' -
.
µµ- .
Id
µµ. 0
,
µµ0 1
$str
µµ2 A
,
µµA B
nameof
µµC I
(
µµI J
Tenant
µµJ P
)
µµP Q
,
µµQ R
tenant
µµS Y
.
µµY Z
Id
µµZ \
.
µµ\ ]
ToString
µµ] e
(
µµe f
)
µµf g
,
µµg h
$"
∂∂ 
$str
∂∂ 
{
∂∂ 
tenant
∂∂ 
.
∂∂ 
Name
∂∂ "
}
∂∂" #
$str
∂∂# ;
{
∂∂; <
string
∂∂< B
.
∂∂B C
Join
∂∂C G
(
∂∂G H
$str
∂∂H L
,
∂∂L M
selectedModules
∂∂N ]
)
∂∂] ^
}
∂∂^ _
$str
∂∂_ `
"
∂∂` a
,
∂∂a b
cancellationToken
∂∂c t
)
∂∂t u
;
∂∂u v
await
∏∏ 
_db
∏∏ 
.
∏∏ 
SaveChangesAsync
∏∏ "
(
∏∏" #
cancellationToken
∏∏# 4
)
∏∏4 5
;
∏∏5 6
return
∫∫ 
tenant
∫∫ 
.
∫∫ 
ToDto
∫∫ 
(
∫∫ 
$num
∫∫ 
)
∫∫ 
;
∫∫ 
}
ªª 
public
ΩΩ 

async
ΩΩ 
Task
ΩΩ 
SetActiveAsync
ΩΩ $
(
ΩΩ$ %
Guid
ææ 
tenantId
ææ 
,
ææ 
bool
øø 
isActive
øø 
,
øø 
Guid
¿¿ 
actorId
¿¿ 
,
¿¿ 
CancellationToken
¡¡ 
cancellationToken
¡¡ +
=
¡¡, -
default
¡¡. 5
)
¡¡5 6
{
¬¬ 
var
√√ 
tenant
√√ 
=
√√ 
await
√√ 
_db
√√ 
.
√√ 
Tenants
√√ &
.
ƒƒ  
IgnoreQueryFilters
ƒƒ 
(
ƒƒ  
)
ƒƒ  !
.
≈≈ !
FirstOrDefaultAsync
≈≈  
(
≈≈  !
t
≈≈! "
=>
≈≈# %
t
≈≈& '
.
≈≈' (
Id
≈≈( *
==
≈≈+ -
tenantId
≈≈. 6
&&
≈≈7 9
!
≈≈: ;
t
≈≈; <
.
≈≈< =
	IsDeleted
≈≈= F
,
≈≈F G
cancellationToken
≈≈H Y
)
≈≈Y Z
??
∆∆ 
throw
∆∆ 
new
∆∆ 
NotFoundException
∆∆ *
(
∆∆* +
nameof
∆∆+ 1
(
∆∆1 2
Tenant
∆∆2 8
)
∆∆8 9
,
∆∆9 :
tenantId
∆∆; C
)
∆∆C D
;
∆∆D E
tenant
»» 
.
»» 
IsActive
»» 
=
»» 
isActive
»» "
;
»»" #
await
   
_audit
   
.
   
LogAsync
   
(
   
actorId
   %
,
  % &
tenant
  ' -
.
  - .
Id
  . 0
,
  0 1
isActive
  2 :
?
  ; <
$str
  = N
:
  O P
$str
  Q b
,
  b c
nameof
ÀÀ 
(
ÀÀ 
Tenant
ÀÀ 
)
ÀÀ 
,
ÀÀ 
tenant
ÀÀ "
.
ÀÀ" #
Id
ÀÀ# %
.
ÀÀ% &
ToString
ÀÀ& .
(
ÀÀ. /
)
ÀÀ/ 0
,
ÀÀ0 1
null
ÀÀ2 6
,
ÀÀ6 7
cancellationToken
ÀÀ8 I
)
ÀÀI J
;
ÀÀJ K
await
ÃÃ 
_db
ÃÃ 
.
ÃÃ 
SaveChangesAsync
ÃÃ "
(
ÃÃ" #
cancellationToken
ÃÃ# 4
)
ÃÃ4 5
;
ÃÃ5 6
}
ÕÕ 
public
œœ 

async
œœ 
Task
œœ 
<
œœ 
TenantAccessDto
œœ %
>
œœ% &
GetAccessAsync
œœ' 5
(
œœ5 6
Guid
œœ6 :
tenantId
œœ; C
,
œœC D
CancellationToken
œœE V
cancellationToken
œœW h
=
œœi j
default
œœk r
)
œœr s
{
–– 
var
—— 
tenant
—— 
=
—— 
await
—— 
_db
—— 
.
—— 
Tenants
—— &
.
““  
IgnoreQueryFilters
““ 
(
““  
)
““  !
.
”” 
AsNoTracking
”” 
(
”” 
)
”” 
.
‘‘ !
FirstOrDefaultAsync
‘‘  
(
‘‘  !
t
‘‘! "
=>
‘‘# %
t
‘‘& '
.
‘‘' (
Id
‘‘( *
==
‘‘+ -
tenantId
‘‘. 6
&&
‘‘7 9
!
‘‘: ;
t
‘‘; <
.
‘‘< =
	IsDeleted
‘‘= F
,
‘‘F G
cancellationToken
‘‘H Y
)
‘‘Y Z
??
’’ 
throw
’’ 
new
’’ 
NotFoundException
’’ *
(
’’* +
nameof
’’+ 1
(
’’1 2
Tenant
’’2 8
)
’’8 9
,
’’9 :
tenantId
’’; C
)
’’C D
;
’’D E
var
◊◊ 

moduleRows
◊◊ 
=
◊◊ 
await
◊◊ 
_db
◊◊ "
.
◊◊" #
TenantModules
◊◊# 0
.
ÿÿ  
IgnoreQueryFilters
ÿÿ 
(
ÿÿ  
)
ÿÿ  !
.
ŸŸ 
AsNoTracking
ŸŸ 
(
ŸŸ 
)
ŸŸ 
.
⁄⁄ 
Where
⁄⁄ 
(
⁄⁄ 
m
⁄⁄ 
=>
⁄⁄ 
m
⁄⁄ 
.
⁄⁄ 
TenantId
⁄⁄ "
==
⁄⁄# %
tenantId
⁄⁄& .
)
⁄⁄. /
.
€€ 
ToListAsync
€€ 
(
€€ 
cancellationToken
€€ *
)
€€* +
;
€€+ ,
var
›› 
pageRows
›› 
=
›› 
await
›› 
_db
››  
.
››  !
TenantPages
››! ,
.
ﬁﬁ  
IgnoreQueryFilters
ﬁﬁ 
(
ﬁﬁ  
)
ﬁﬁ  !
.
ﬂﬂ 
AsNoTracking
ﬂﬂ 
(
ﬂﬂ 
)
ﬂﬂ 
.
‡‡ 
Where
‡‡ 
(
‡‡ 
p
‡‡ 
=>
‡‡ 
p
‡‡ 
.
‡‡ 
TenantId
‡‡ "
==
‡‡# %
tenantId
‡‡& .
)
‡‡. /
.
·· 
ToListAsync
·· 
(
·· 
cancellationToken
·· *
)
··* +
;
··+ ,
var
„„ 
modules
„„ 
=
„„ 
ModuleCatalog
„„ #
.
„„# $
TenantModules
„„$ 1
.
„„1 2
Select
„„2 8
(
„„8 9
module
„„9 ?
=>
„„@ B
{
‰‰ 	
var
ÂÂ 
moduleEnabled
ÂÂ 
=
ÂÂ 

moduleRows
ÂÂ  *
.
ÊÊ 
FirstOrDefault
ÊÊ 
(
ÊÊ  
m
ÊÊ  !
=>
ÊÊ" $
string
ÊÊ% +
.
ÊÊ+ ,
Equals
ÊÊ, 2
(
ÊÊ2 3
m
ÊÊ3 4
.
ÊÊ4 5
	ModuleKey
ÊÊ5 >
,
ÊÊ> ?
module
ÊÊ@ F
.
ÊÊF G
Key
ÊÊG J
,
ÊÊJ K
StringComparison
ÊÊL \
.
ÊÊ\ ]
OrdinalIgnoreCase
ÊÊ] n
)
ÊÊn o
)
ÊÊo p
?
ÁÁ 
.
ÁÁ 
	IsEnabled
ÁÁ 
??
ÁÁ 
false
ÁÁ $
;
ÁÁ$ %
var
ÈÈ 
pages
ÈÈ 
=
ÈÈ 
module
ÈÈ 
.
ÈÈ 
Pages
ÈÈ $
.
ÈÈ$ %
Select
ÈÈ% +
(
ÈÈ+ ,
page
ÈÈ, 0
=>
ÈÈ1 3
{
ÍÍ 
var
ÎÎ 
pageEnabled
ÎÎ 
=
ÎÎ  !
pageRows
ÎÎ" *
.
ÏÏ 
FirstOrDefault
ÏÏ #
(
ÏÏ# $
p
ÏÏ$ %
=>
ÏÏ& (
string
ÏÏ) /
.
ÏÏ/ 0
Equals
ÏÏ0 6
(
ÏÏ6 7
p
ÏÏ7 8
.
ÏÏ8 9
PageKey
ÏÏ9 @
,
ÏÏ@ A
page
ÏÏB F
.
ÏÏF G
Key
ÏÏG J
,
ÏÏJ K
StringComparison
ÏÏL \
.
ÏÏ\ ]
OrdinalIgnoreCase
ÏÏ] n
)
ÏÏn o
)
ÏÏo p
?
ÌÌ 
.
ÌÌ 
	IsEnabled
ÌÌ 
??
ÌÌ  "
false
ÌÌ# (
;
ÌÌ( )
return
ÔÔ 
new
ÔÔ 
PageAccessDto
ÔÔ (
(
ÔÔ( )
page
ÔÔ) -
.
ÔÔ- .
Key
ÔÔ. 1
,
ÔÔ1 2
page
ÔÔ3 7
.
ÔÔ7 8
Name
ÔÔ8 <
,
ÔÔ< =
page
ÔÔ> B
.
ÔÔB C
Route
ÔÔC H
,
ÔÔH I
page
ÔÔJ N
.
ÔÔN O
Description
ÔÔO Z
,
ÔÔZ [
moduleEnabled
 !
&&
" $
pageEnabled
% 0
)
0 1
;
1 2
}
ÒÒ 
)
ÒÒ 
.
ÒÒ 
ToList
ÒÒ 
(
ÒÒ 
)
ÒÒ 
;
ÒÒ 
return
ÛÛ 
new
ÛÛ 
ModuleAccessDto
ÛÛ &
(
ÛÛ& '
module
ÛÛ' -
.
ÛÛ- .
Key
ÛÛ. 1
,
ÛÛ1 2
module
ÛÛ3 9
.
ÛÛ9 :
Name
ÛÛ: >
,
ÛÛ> ?
module
ÛÛ@ F
.
ÛÛF G
Description
ÛÛG R
,
ÛÛR S
module
ÛÛT Z
.
ÛÛZ [
Icon
ÛÛ[ _
,
ÛÛ_ `
moduleEnabled
ÙÙ 
,
ÙÙ 
pages
ÙÙ $
)
ÙÙ$ %
;
ÙÙ% &
}
ıı 	
)
ıı	 

.
ıı
 
ToList
ıı 
(
ıı 
)
ıı 
;
ıı 
return
˜˜ 
new
˜˜ 
TenantAccessDto
˜˜ "
(
˜˜" #
tenant
˜˜# )
.
˜˜) *
Id
˜˜* ,
,
˜˜, -
tenant
˜˜. 4
.
˜˜4 5
Name
˜˜5 9
,
˜˜9 :
tenant
˜˜; A
.
˜˜A B
Slug
˜˜B F
,
˜˜F G
tenant
˜˜H N
.
˜˜N O
IsActive
˜˜O W
,
˜˜W X
modules
˜˜Y `
)
˜˜` a
;
˜˜a b
}
¯¯ 
public
˙˙ 

async
˙˙ 
Task
˙˙ 
SaveAccessAsync
˙˙ %
(
˙˙% &%
SaveTenantAccessRequest
˚˚ 
request
˚˚  '
,
˚˚' (
Guid
¸¸ 
actorId
¸¸ 
,
¸¸ 
CancellationToken
˝˝ 
cancellationToken
˝˝ +
=
˝˝, -
default
˝˝. 5
)
˝˝5 6
{
˛˛ 
var
ˇˇ 
tenant
ˇˇ 
=
ˇˇ 
await
ˇˇ 
_db
ˇˇ 
.
ˇˇ 
Tenants
ˇˇ &
.
ÄÄ  
IgnoreQueryFilters
ÄÄ 
(
ÄÄ  
)
ÄÄ  !
.
ÅÅ !
FirstOrDefaultAsync
ÅÅ  
(
ÅÅ  !
t
ÅÅ! "
=>
ÅÅ# %
t
ÅÅ& '
.
ÅÅ' (
Id
ÅÅ( *
==
ÅÅ+ -
request
ÅÅ. 5
.
ÅÅ5 6
TenantId
ÅÅ6 >
&&
ÅÅ? A
!
ÅÅB C
t
ÅÅC D
.
ÅÅD E
	IsDeleted
ÅÅE N
,
ÅÅN O
cancellationToken
ÅÅP a
)
ÅÅa b
??
ÇÇ 
throw
ÇÇ 
new
ÇÇ 
NotFoundException
ÇÇ *
(
ÇÇ* +
nameof
ÇÇ+ 1
(
ÇÇ1 2
Tenant
ÇÇ2 8
)
ÇÇ8 9
,
ÇÇ9 :
request
ÇÇ; B
.
ÇÇB C
TenantId
ÇÇC K
)
ÇÇK L
;
ÇÇL M
var
ÑÑ 
enabledModules
ÑÑ 
=
ÑÑ 
new
ÑÑ  
HashSet
ÑÑ! (
<
ÑÑ( )
string
ÑÑ) /
>
ÑÑ/ 0
(
ÑÑ0 1
request
ÑÑ1 8
.
ÑÑ8 9
EnabledModules
ÑÑ9 G
,
ÑÑG H
StringComparer
ÑÑI W
.
ÑÑW X
OrdinalIgnoreCase
ÑÑX i
)
ÑÑi j
;
ÑÑj k
var
ÖÖ 
enabledPages
ÖÖ 
=
ÖÖ 
new
ÖÖ 
HashSet
ÖÖ &
<
ÖÖ& '
string
ÖÖ' -
>
ÖÖ- .
(
ÖÖ. /
request
ÖÖ/ 6
.
ÖÖ6 7
EnabledPages
ÖÖ7 C
,
ÖÖC D
StringComparer
ÖÖE S
.
ÖÖS T
OrdinalIgnoreCase
ÖÖT e
)
ÖÖe f
;
ÖÖf g
var
ÜÜ 
now
ÜÜ 
=
ÜÜ 
_clock
ÜÜ 
.
ÜÜ 
UtcNow
ÜÜ 
;
ÜÜ  
var
àà 

moduleRows
àà 
=
àà 
await
àà 
_db
àà "
.
àà" #
TenantModules
àà# 0
.
ââ  
IgnoreQueryFilters
ââ 
(
ââ  
)
ââ  !
.
ää 
Where
ää 
(
ää 
m
ää 
=>
ää 
m
ää 
.
ää 
TenantId
ää "
==
ää# %
tenant
ää& ,
.
ää, -
Id
ää- /
)
ää/ 0
.
ãã 
ToListAsync
ãã 
(
ãã 
cancellationToken
ãã *
)
ãã* +
;
ãã+ ,
var
çç 
pageRows
çç 
=
çç 
await
çç 
_db
çç  
.
çç  !
TenantPages
çç! ,
.
éé  
IgnoreQueryFilters
éé 
(
éé  
)
éé  !
.
èè 
Where
èè 
(
èè 
p
èè 
=>
èè 
p
èè 
.
èè 
TenantId
èè "
==
èè# %
tenant
èè& ,
.
èè, -
Id
èè- /
)
èè/ 0
.
êê 
ToListAsync
êê 
(
êê 
cancellationToken
êê *
)
êê* +
;
êê+ ,
var
íí 
enabledModuleKeys
íí 
=
íí 
new
íí  #
List
íí$ (
<
íí( )
string
íí) /
>
íí/ 0
(
íí0 1
)
íí1 2
;
íí2 3
foreach
îî 
(
îî 
var
îî 
module
îî 
in
îî 
ModuleCatalog
îî ,
.
îî, -
TenantModules
îî- :
)
îî: ;
{
ïï 	
var
ññ 
moduleEnabled
ññ 
=
ññ 
enabledModules
ññ  .
.
ññ. /
Contains
ññ/ 7
(
ññ7 8
module
ññ8 >
.
ññ> ?
Key
ññ? B
)
ññB C
;
ññC D
if
óó 
(
óó 
moduleEnabled
óó 
)
óó 
{
òò 
enabledModuleKeys
ôô !
.
ôô! "
Add
ôô" %
(
ôô% &
module
ôô& ,
.
ôô, -
Key
ôô- 0
)
ôô0 1
;
ôô1 2
}
öö 
var
úú 
	moduleRow
úú 
=
úú 

moduleRows
úú &
.
úú& '
FirstOrDefault
úú' 5
(
úú5 6
m
úú6 7
=>
úú8 :
string
ùù 
.
ùù 
Equals
ùù 
(
ùù 
m
ùù 
.
ùù  
	ModuleKey
ùù  )
,
ùù) *
module
ùù+ 1
.
ùù1 2
Key
ùù2 5
,
ùù5 6
StringComparison
ùù7 G
.
ùùG H
OrdinalIgnoreCase
ùùH Y
)
ùùY Z
)
ùùZ [
;
ùù[ \
if
üü 
(
üü 
	moduleRow
üü 
is
üü 
null
üü !
)
üü! "
{
†† 
	moduleRow
°° 
=
°° 
new
°° 
TenantModule
°°  ,
{
°°- .
TenantId
°°/ 7
=
°°8 9
tenant
°°: @
.
°°@ A
Id
°°A C
,
°°C D
	ModuleKey
°°E N
=
°°O P
module
°°Q W
.
°°W X
Key
°°X [
}
°°\ ]
;
°°] ^
_db
¢¢ 
.
¢¢ 
TenantModules
¢¢ !
.
¢¢! "
Add
¢¢" %
(
¢¢% &
	moduleRow
¢¢& /
)
¢¢/ 0
;
¢¢0 1
}
££ 
	moduleRow
•• 
.
•• 
	IsEnabled
•• 
=
••  !
moduleEnabled
••" /
;
••/ 0
	moduleRow
¶¶ 
.
¶¶ 
EnabledAtUtc
¶¶ "
=
¶¶# $
moduleEnabled
¶¶% 2
?
¶¶3 4
now
¶¶5 8
:
¶¶9 :
null
¶¶; ?
;
¶¶? @
foreach
®® 
(
®® 
var
®® 
page
®® 
in
®®  
module
®®! '
.
®®' (
Pages
®®( -
)
®®- .
{
©© 
var
™™ 
pageEnabled
™™ 
=
™™  !
moduleEnabled
™™" /
&&
™™0 2
enabledPages
™™3 ?
.
™™? @
Contains
™™@ H
(
™™H I
page
™™I M
.
™™M N
Key
™™N Q
)
™™Q R
;
™™R S
var
´´ 
pageRow
´´ 
=
´´ 
pageRows
´´ &
.
´´& '
FirstOrDefault
´´' 5
(
´´5 6
p
´´6 7
=>
´´8 :
string
¨¨ 
.
¨¨ 
Equals
¨¨ !
(
¨¨! "
p
¨¨" #
.
¨¨# $
PageKey
¨¨$ +
,
¨¨+ ,
page
¨¨- 1
.
¨¨1 2
Key
¨¨2 5
,
¨¨5 6
StringComparison
¨¨7 G
.
¨¨G H
OrdinalIgnoreCase
¨¨H Y
)
¨¨Y Z
)
¨¨Z [
;
¨¨[ \
if
ÆÆ 
(
ÆÆ 
pageRow
ÆÆ 
is
ÆÆ 
null
ÆÆ #
)
ÆÆ# $
{
ØØ 
pageRow
∞∞ 
=
∞∞ 
new
∞∞ !

TenantPage
∞∞" ,
{
±± 
TenantId
≤≤  
=
≤≤! "
tenant
≤≤# )
.
≤≤) *
Id
≤≤* ,
,
≤≤, -
	ModuleKey
≥≥ !
=
≥≥" #
module
≥≥$ *
.
≥≥* +
Key
≥≥+ .
,
≥≥. /
PageKey
¥¥ 
=
¥¥  !
page
¥¥" &
.
¥¥& '
Key
¥¥' *
}
µµ 
;
µµ 
_db
∂∂ 
.
∂∂ 
TenantPages
∂∂ #
.
∂∂# $
Add
∂∂$ '
(
∂∂' (
pageRow
∂∂( /
)
∂∂/ 0
;
∂∂0 1
}
∑∑ 
pageRow
ππ 
.
ππ 
	IsEnabled
ππ !
=
ππ" #
pageEnabled
ππ$ /
;
ππ/ 0
pageRow
∫∫ 
.
∫∫ 
EnabledAtUtc
∫∫ $
=
∫∫% &
pageEnabled
∫∫' 2
?
∫∫3 4
now
∫∫5 8
:
∫∫9 :
null
∫∫; ?
;
∫∫? @
}
ªª 
}
ºº 	
await
ææ 
_audit
ææ 
.
ææ 
LogAsync
ææ 
(
ææ 
actorId
ææ %
,
ææ% &
tenant
ææ' -
.
ææ- .
Id
ææ. 0
,
ææ0 1
$str
ææ2 G
,
ææG H
nameof
ææI O
(
ææO P
Tenant
ææP V
)
ææV W
,
ææW X
tenant
ææY _
.
ææ_ `
Id
ææ` b
.
ææb c
ToString
ææc k
(
ææk l
)
ææl m
,
ææm n
$"
øø 
$str
øø 
{
øø  
string
øø  &
.
øø& '
Join
øø' +
(
øø+ ,
$str
øø, 0
,
øø0 1
enabledModuleKeys
øø2 C
)
øøC D
}
øøD E
"
øøE F
,
øøF G
cancellationToken
øøH Y
)
øøY Z
;
øøZ [
await
¡¡ 
_db
¡¡ 
.
¡¡ 
SaveChangesAsync
¡¡ "
(
¡¡" #
cancellationToken
¡¡# 4
)
¡¡4 5
;
¡¡5 6
}
¬¬ 
public
ƒƒ 

async
ƒƒ 
Task
ƒƒ *
ApplyModuleToAllTenantsAsync
ƒƒ 2
(
ƒƒ2 3
string
≈≈ 
	moduleKey
≈≈ 
,
≈≈ 
bool
∆∆ 
enabled
∆∆ 
,
∆∆ 
Guid
«« 
actorId
«« 
,
«« 
CancellationToken
»» 
cancellationToken
»» +
=
»», -
default
»». 5
)
»»5 6
{
…… 
var
   
module
   
=
   
ModuleCatalog
   "
.
  " #
TenantModules
  # 0
.
  0 1
FirstOrDefault
  1 ?
(
  ? @
m
  @ A
=>
  B D
string
ÀÀ 
.
ÀÀ 
Equals
ÀÀ 
(
ÀÀ 
m
ÀÀ 
.
ÀÀ 
Key
ÀÀ 
,
ÀÀ  
	moduleKey
ÀÀ! *
,
ÀÀ* +
StringComparison
ÀÀ, <
.
ÀÀ< =
OrdinalIgnoreCase
ÀÀ= N
)
ÀÀN O
)
ÀÀO P
??
ÃÃ 
throw
ÃÃ 
new
ÃÃ $
ValidationAppException
ÃÃ /
(
ÃÃ/ 0
$"
ÃÃ0 2
$str
ÃÃ2 B
{
ÃÃB C
	moduleKey
ÃÃC L
}
ÃÃL M
$str
ÃÃM O
"
ÃÃO P
)
ÃÃP Q
;
ÃÃQ R
var
ŒŒ 
tenants
ŒŒ 
=
ŒŒ 
await
ŒŒ 
_db
ŒŒ 
.
ŒŒ  
Tenants
ŒŒ  '
.
œœ  
IgnoreQueryFilters
œœ 
(
œœ  
)
œœ  !
.
–– 
Where
–– 
(
–– 
t
–– 
=>
–– 
!
–– 
t
–– 
.
–– 
	IsDeleted
–– $
&&
––% '
t
––( )
.
––) *
IsActive
––* 2
)
––2 3
.
—— 
ToListAsync
—— 
(
—— 
cancellationToken
—— *
)
——* +
;
——+ ,
var
”” 
now
”” 
=
”” 
_clock
”” 
.
”” 
UtcNow
”” 
;
””  
var
‘‘ 
	tenantIds
‘‘ 
=
‘‘ 
tenants
‘‘ 
.
‘‘  
Select
‘‘  &
(
‘‘& '
t
‘‘' (
=>
‘‘) +
t
‘‘, -
.
‘‘- .
Id
‘‘. 0
)
‘‘0 1
.
‘‘1 2
ToList
‘‘2 8
(
‘‘8 9
)
‘‘9 :
;
‘‘: ;
var
÷÷ 

moduleRows
÷÷ 
=
÷÷ 
await
÷÷ 
_db
÷÷ "
.
÷÷" #
TenantModules
÷÷# 0
.
◊◊  
IgnoreQueryFilters
◊◊ 
(
◊◊  
)
◊◊  !
.
ÿÿ 
Where
ÿÿ 
(
ÿÿ 
m
ÿÿ 
=>
ÿÿ 
	tenantIds
ÿÿ !
.
ÿÿ! "
Contains
ÿÿ" *
(
ÿÿ* +
m
ÿÿ+ ,
.
ÿÿ, -
TenantId
ÿÿ- 5
)
ÿÿ5 6
&&
ÿÿ7 9
m
ŸŸ 
.
ŸŸ 
	ModuleKey
ŸŸ #
==
ŸŸ$ &
module
ŸŸ' -
.
ŸŸ- .
Key
ŸŸ. 1
)
ŸŸ1 2
.
⁄⁄ 
ToListAsync
⁄⁄ 
(
⁄⁄ 
cancellationToken
⁄⁄ *
)
⁄⁄* +
;
⁄⁄+ ,
var
‹‹ 
pageRows
‹‹ 
=
‹‹ 
await
‹‹ 
_db
‹‹  
.
‹‹  !
TenantPages
‹‹! ,
.
››  
IgnoreQueryFilters
›› 
(
››  
)
››  !
.
ﬁﬁ 
Where
ﬁﬁ 
(
ﬁﬁ 
p
ﬁﬁ 
=>
ﬁﬁ 
	tenantIds
ﬁﬁ !
.
ﬁﬁ! "
Contains
ﬁﬁ" *
(
ﬁﬁ* +
p
ﬁﬁ+ ,
.
ﬁﬁ, -
TenantId
ﬁﬁ- 5
)
ﬁﬁ5 6
&&
ﬁﬁ7 9
p
ﬂﬂ 
.
ﬂﬂ 
	ModuleKey
ﬂﬂ #
==
ﬂﬂ$ &
module
ﬂﬂ' -
.
ﬂﬂ- .
Key
ﬂﬂ. 1
)
ﬂﬂ1 2
.
‡‡ 
ToListAsync
‡‡ 
(
‡‡ 
cancellationToken
‡‡ *
)
‡‡* +
;
‡‡+ ,
foreach
‚‚ 
(
‚‚ 
var
‚‚ 
tenant
‚‚ 
in
‚‚ 
tenants
‚‚ &
)
‚‚& '
{
„„ 	
var
‰‰ 
	moduleRow
‰‰ 
=
‰‰ 

moduleRows
‰‰ &
.
‰‰& '
FirstOrDefault
‰‰' 5
(
‰‰5 6
m
‰‰6 7
=>
‰‰8 :
m
‰‰; <
.
‰‰< =
TenantId
‰‰= E
==
‰‰F H
tenant
‰‰I O
.
‰‰O P
Id
‰‰P R
)
‰‰R S
;
‰‰S T
if
ÂÂ 
(
ÂÂ 
	moduleRow
ÂÂ 
is
ÂÂ 
null
ÂÂ !
)
ÂÂ! "
{
ÊÊ 
	moduleRow
ÁÁ 
=
ÁÁ 
new
ÁÁ 
TenantModule
ÁÁ  ,
{
ÁÁ- .
TenantId
ÁÁ/ 7
=
ÁÁ8 9
tenant
ÁÁ: @
.
ÁÁ@ A
Id
ÁÁA C
,
ÁÁC D
	ModuleKey
ÁÁE N
=
ÁÁO P
module
ÁÁQ W
.
ÁÁW X
Key
ÁÁX [
}
ÁÁ\ ]
;
ÁÁ] ^
_db
ËË 
.
ËË 
TenantModules
ËË !
.
ËË! "
Add
ËË" %
(
ËË% &
	moduleRow
ËË& /
)
ËË/ 0
;
ËË0 1
}
ÈÈ 
	moduleRow
ÎÎ 
.
ÎÎ 
	IsEnabled
ÎÎ 
=
ÎÎ  !
enabled
ÎÎ" )
;
ÎÎ) *
	moduleRow
ÏÏ 
.
ÏÏ 
EnabledAtUtc
ÏÏ "
=
ÏÏ# $
enabled
ÏÏ% ,
?
ÏÏ- .
now
ÏÏ/ 2
:
ÏÏ3 4
null
ÏÏ5 9
;
ÏÏ9 :
foreach
ÓÓ 
(
ÓÓ 
var
ÓÓ 
page
ÓÓ 
in
ÓÓ  
module
ÓÓ! '
.
ÓÓ' (
Pages
ÓÓ( -
)
ÓÓ- .
{
ÔÔ 
var
 
pageRow
 
=
 
pageRows
 &
.
& '
FirstOrDefault
' 5
(
5 6
p
6 7
=>
8 :
p
ÒÒ 
.
ÒÒ 
TenantId
ÒÒ 
==
ÒÒ !
tenant
ÒÒ" (
.
ÒÒ( )
Id
ÒÒ) +
&&
ÒÒ, .
string
ÚÚ 
.
ÚÚ 
Equals
ÚÚ !
(
ÚÚ! "
p
ÚÚ" #
.
ÚÚ# $
PageKey
ÚÚ$ +
,
ÚÚ+ ,
page
ÚÚ- 1
.
ÚÚ1 2
Key
ÚÚ2 5
,
ÚÚ5 6
StringComparison
ÚÚ7 G
.
ÚÚG H
OrdinalIgnoreCase
ÚÚH Y
)
ÚÚY Z
)
ÚÚZ [
;
ÚÚ[ \
if
ÙÙ 
(
ÙÙ 
pageRow
ÙÙ 
is
ÙÙ 
null
ÙÙ #
)
ÙÙ# $
{
ıı 
pageRow
ˆˆ 
=
ˆˆ 
new
ˆˆ !

TenantPage
ˆˆ" ,
{
˜˜ 
TenantId
¯¯  
=
¯¯! "
tenant
¯¯# )
.
¯¯) *
Id
¯¯* ,
,
¯¯, -
	ModuleKey
˘˘ !
=
˘˘" #
module
˘˘$ *
.
˘˘* +
Key
˘˘+ .
,
˘˘. /
PageKey
˙˙ 
=
˙˙  !
page
˙˙" &
.
˙˙& '
Key
˙˙' *
}
˚˚ 
;
˚˚ 
_db
¸¸ 
.
¸¸ 
TenantPages
¸¸ #
.
¸¸# $
Add
¸¸$ '
(
¸¸' (
pageRow
¸¸( /
)
¸¸/ 0
;
¸¸0 1
}
˝˝ 
pageRow
ˇˇ 
.
ˇˇ 
	IsEnabled
ˇˇ !
=
ˇˇ" #
enabled
ˇˇ$ +
;
ˇˇ+ ,
pageRow
ÄÄ 
.
ÄÄ 
EnabledAtUtc
ÄÄ $
=
ÄÄ% &
enabled
ÄÄ' .
?
ÄÄ/ 0
now
ÄÄ1 4
:
ÄÄ5 6
null
ÄÄ7 ;
;
ÄÄ; <
}
ÅÅ 
}
ÇÇ 	
await
ÑÑ 
_audit
ÑÑ 
.
ÑÑ 
LogAsync
ÑÑ 
(
ÑÑ 
actorId
ÑÑ %
,
ÑÑ% &
null
ÑÑ' +
,
ÑÑ+ ,
enabled
ÑÑ- 4
?
ÑÑ5 6
$str
ÑÑ7 S
:
ÑÑT U
$str
ÑÑV s
,
ÑÑs t
nameof
ÖÖ 
(
ÖÖ 
TenantModule
ÖÖ 
)
ÖÖ  
,
ÖÖ  !
module
ÖÖ" (
.
ÖÖ( )
Key
ÖÖ) ,
,
ÖÖ, -
$"
ÖÖ. 0
{
ÖÖ0 1
tenants
ÖÖ1 8
.
ÖÖ8 9
Count
ÖÖ9 >
}
ÖÖ> ?
$str
ÖÖ? R
"
ÖÖR S
,
ÖÖS T
cancellationToken
ÖÖU f
)
ÖÖf g
;
ÖÖg h
await
áá 
_db
áá 
.
áá 
SaveChangesAsync
áá "
(
áá" #
cancellationToken
áá# 4
)
áá4 5
;
áá5 6
}
àà 
}ââ ˇI
nC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Administration\Services\AuthenticationService.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Administration  .
.. /
Services/ 7
;7 8
public

 
sealed

 
class

 !
AuthenticationService

 )
:

* +"
IAuthenticationService

, B
{ 
private 
readonly !
IApplicationDbContext *
_db+ .
;. /
private 
readonly 
IPasswordHasher $
_passwordHasher% 4
;4 5
private 
readonly 
IDateTimeProvider &
_clock' -
;- .
public 
!
AuthenticationService  
(  !!
IApplicationDbContext 
db  
,  !
IPasswordHasher 
passwordHasher &
,& '
IDateTimeProvider 
clock 
)  
{ 
_db 
= 
db 
; 
_passwordHasher 
= 
passwordHasher (
;( )
_clock 
= 
clock 
; 
} 
public 

async 
Task 
< 
AuthenticatedUser '
?' (
>( )$
ValidateCredentialsAsync* B
(B C
LoginRequest 
request 
, 
CancellationToken 
cancellationToken +
=, -
default. 5
)5 6
{ 
var 
email 
= 
request 
. 
Email !
.! "
NormalizeEmail" 0
(0 1
)1 2
;2 3
var 
slug 
= 
string 
. 
IsNullOrWhiteSpace ,
(, -
request- 4
.4 5

TenantSlug5 ?
)? @
?   
null   
:!! 
request!! 
.!! 

TenantSlug!!  
.!!  !
ToSlug!!! '
(!!' (
)!!( )
;!!) *
var## 
tenant## 
=## 
default## 
(## 
Tenant## #
)### $
;##$ %
if%% 

(%% 
slug%% 
is%% 
not%% 
null%% 
)%% 
{&& 	
tenant'' 
='' 
await'' 
_db'' 
.'' 
Tenants'' &
.(( 
IgnoreQueryFilters(( #
(((# $
)(($ %
.)) 
AsNoTracking)) 
()) 
))) 
.** 
FirstOrDefaultAsync** $
(**$ %
t**% &
=>**' )
t*** +
.**+ ,
Slug**, 0
==**1 3
slug**4 8
&&**9 ;
!**< =
t**= >
.**> ?
	IsDeleted**? H
,**H I
cancellationToken**J [
)**[ \
;**\ ]
if,, 
(,, 
tenant,, 
is,, 
null,, 
||,, !
!,," #
tenant,,# )
.,,) *
IsActive,,* 2
),,2 3
{-- 
return.. 
null.. 
;.. 
}// 
}00 	
var22 
query22 
=22 
_db22 
.22 
Users22 
.33 
IgnoreQueryFilters33 
(33  
)33  !
.44 
AsNoTracking44 
(44 
)44 
.55 
Where55 
(55 
u55 
=>55 
u55 
.55 
NormalizedEmail55 )
==55* ,
email55- 2
&&553 5
u556 7
.557 8
IsActive558 @
&&55A C
!55D E
u55E F
.55F G
	IsDeleted55G P
)55P Q
;55Q R
var77 
user77 
=77 
slug77 
is77 
not77 
null77 #
?88 
await88 
query88 
.88 
FirstOrDefaultAsync88 -
(88- .
u88. /
=>880 2
u883 4
.884 5
TenantId885 =
==88> @
tenant88A G
!88G H
.88H I
Id88I K
&&88L N
!88O P
u88P Q
.88Q R
IsHost88R X
,88X Y
cancellationToken88Z k
)88k l
:99 
await99 
query99 
.99 
FirstOrDefaultAsync99 -
(99- .
u99. /
=>990 2
u993 4
.994 5
IsHost995 ;
&&99< >
u99? @
.99@ A
TenantId99A I
==99J L
null99M Q
,99Q R
cancellationToken99S d
)99d e
;99e f
if;; 

(;; 
user;; 
is;; 
null;; 
||;; 
!;; 
_passwordHasher;; ,
.;;, -
Verify;;- 3
(;;3 4
request;;4 ;
.;;; <
Password;;< D
,;;D E
user;;F J
.;;J K
PasswordHash;;K W
);;W X
);;X Y
{<< 	
return== 
null== 
;== 
}>> 	
if@@ 

(@@ 
user@@ 
.@@ 
TenantId@@ 
is@@ 
Guid@@ !
tenantId@@" *
)@@* +
{AA 	
tenantBB 
??=BB 
awaitBB 
_dbBB  
.BB  !
TenantsBB! (
.CC 
IgnoreQueryFiltersCC #
(CC# $
)CC$ %
.DD 
AsNoTrackingDD 
(DD 
)DD 
.EE 
FirstOrDefaultAsyncEE $
(EE$ %
tEE% &
=>EE' )
tEE* +
.EE+ ,
IdEE, .
==EE/ 1
tenantIdEE2 :
&&EE; =
!EE> ?
tEE? @
.EE@ A
	IsDeletedEEA J
,EEJ K
cancellationTokenEEL ]
)EE] ^
;EE^ _
ifGG 
(GG 
tenantGG 
isGG 
nullGG 
||GG !
!GG" #
tenantGG# )
.GG) *
IsActiveGG* 2
)GG2 3
{HH 
returnII 
nullII 
;II 
}JJ 
}KK 	
varMM 
roleIdsMM 
=MM 
awaitMM 
_dbMM 
.MM  
	UserRolesMM  )
.NN 
IgnoreQueryFiltersNN 
(NN  
)NN  !
.OO 
AsNoTrackingOO 
(OO 
)OO 
.PP 
WherePP 
(PP 
rPP 
=>PP 
rPP 
.PP 
UserIdPP  
==PP! #
userPP$ (
.PP( )
IdPP) +
)PP+ ,
.QQ 
SelectQQ 
(QQ 
rQQ 
=>QQ 
rQQ 
.QQ 
RoleIdQQ !
)QQ! "
.RR 
ToListAsyncRR 
(RR 
cancellationTokenRR *
)RR* +
;RR+ ,
varTT 
rolesTT 
=TT 
awaitTT 
_dbTT 
.TT 
RolesTT #
.UU 
IgnoreQueryFiltersUU 
(UU  
)UU  !
.VV 
AsNoTrackingVV 
(VV 
)VV 
.WW 
WhereWW 
(WW 
rWW 
=>WW 
roleIdsWW 
.WW  
ContainsWW  (
(WW( )
rWW) *
.WW* +
IdWW+ -
)WW- .
&&WW/ 1
!WW2 3
rWW3 4
.WW4 5
	IsDeletedWW5 >
)WW> ?
.XX 
SelectXX 
(XX 
rXX 
=>XX 
rXX 
.XX 
NameXX 
)XX  
.YY 
ToListAsyncYY 
(YY 
cancellationTokenYY *
)YY* +
;YY+ ,
var[[ 
trackedUser[[ 
=[[ 
await[[ 
_db[[  #
.[[# $
Users[[$ )
.\\ 
IgnoreQueryFilters\\ 
(\\  
)\\  !
.]] 

FirstAsync]] 
(]] 
u]] 
=>]] 
u]] 
.]] 
Id]] !
==]]" $
user]]% )
.]]) *
Id]]* ,
,]], -
cancellationToken]]. ?
)]]? @
;]]@ A
trackedUser__ 
.__ 
LastLoginAtUtc__ "
=__# $
_clock__% +
.__+ ,
UtcNow__, 2
;__2 3
await`` 
_db`` 
.`` 
SaveChangesAsync`` "
(``" #
cancellationToken``# 4
)``4 5
;``5 6
returnbb 
newbb 
AuthenticatedUserbb $
(bb$ %
usercc 
.cc 
Idcc 
,cc 
userdd 
.dd 
Emaildd 
,dd 
useree 
.ee 
DisplayNameee 
,ee 
userff 
.ff 
IsHostff 
,ff 
usergg 
.gg 
TenantIdgg 
,gg 
tenanthh 
?hh 
.hh 
Slughh 
,hh 
tenantii 
?ii 
.ii 
Nameii 
,ii 
rolesjj 
)jj 
;jj 
}kk 
}ll 
eC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Administration\Services\AuditService.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Administration  .
.. /
Services/ 7
;7 8
public 
sealed 
class 
AuditService  
:! "
IAuditService# 0
{ 
private		 
readonly		 !
IApplicationDbContext		 *
_db		+ .
;		. /
private

 
readonly

 
IDateTimeProvider

 &
_clock

' -
;

- .
private 
readonly 
ICurrentUserService (
_currentUser) 5
;5 6
public 

AuditService 
( !
IApplicationDbContext -
db. 0
,0 1
IDateTimeProvider2 C
clockD I
,I J
ICurrentUserServiceK ^
currentUser_ j
)j k
{ 
_db 
= 
db 
; 
_clock 
= 
clock 
; 
_currentUser 
= 
currentUser "
;" #
} 
public 

Task 
LogAsync 
( 
Guid 
? 
actorId 
, 
Guid 
? 
tenantId 
, 
string 
action 
, 
string 

entityName 
, 
string 
? 
entityId 
= 
null 
,  
string 
? 
details 
= 
null 
, 
CancellationToken 
cancellationToken +
=, -
default. 5
)5 6
{ 
_db 
. 
	AuditLogs 
. 
Add 
( 
new 
AuditLog &
{ 	
TenantId 
= 
tenantId 
,  
UserId   
=   
actorId   
,   
UserName!! 
=!! 
_currentUser!! #
.!!# $
UserName!!$ ,
??!!- /
actorId!!0 7
?!!7 8
.!!8 9
ToString!!9 A
(!!A B
)!!B C
??!!D F
$str!!G O
,!!O P
Action"" 
="" 
action"" 
,"" 

EntityName## 
=## 

entityName## #
,### $
EntityId$$ 
=$$ 
entityId$$ 
,$$  
Details%% 
=%% 
details%% 
,%% 
TimestampUtc&& 
=&& 
_clock&& !
.&&! "
UtcNow&&" (
}'' 	
)''	 

;''
 
return)) 
Task)) 
.)) 
CompletedTask)) !
;))! "
}** 
}++ ö
oC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Administration\Mappings\AdministrationMappings.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Administration  .
.. /
Mappings/ 7
;7 8
public 
static 
class "
AdministrationMappings *
{ 
public 

static 
UserDto 
ToDto 
(  
this  $
AppUser% ,
user- 1
,1 2
IReadOnlyList3 @
<@ A
stringA G
>G H
rolesI N
)N O
=>P R
new		 
(		 
user		 
.		 
Id		 
,		 
user		 
.		 
Email		 
,		  
user		! %
.		% &
DisplayName		& 1
,		1 2
user		3 7
.		7 8
IsActive		8 @
,		@ A
user		B F
.		F G
IsHost		G M
,		M N
roles		O T
,		T U
user		V Z
.		Z [
CreatedAtUtc		[ g
)		g h
;		h i
public 

static 
	TenantDto 
ToDto !
(! "
this" &
Tenant' -
tenant. 4
,4 5
int6 9
	userCount: C
)C D
=>E G
new 
( 
tenant 
. 
Id 
, 
tenant 
. 
Name "
," #
tenant$ *
.* +
Slug+ /
,/ 0
tenant1 7
.7 8
IsActive8 @
,@ A
tenantB H
.H I
PlanI M
,M N
tenantO U
.U V
CreatedAtUtcV b
,b c
	userCountd m
)m n
;n o
} ‰0
sC:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Administration\Interfaces\AdministrationInterfaces.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Administration  .
.. /

Interfaces/ 9
;9 :
public 
	interface $
ITenantManagementService )
{ 
Task 
< 	
IReadOnlyList	 
< 
	TenantDto  
>  !
>! "
GetAllAsync# .
(. /
CancellationToken/ @
cancellationTokenA R
=S T
defaultU \
)\ ]
;] ^
Task 
< 	
	TenantDto	 
? 
> 
GetAsync 
( 
Guid "
tenantId# +
,+ ,
CancellationToken- >
cancellationToken? P
=Q R
defaultS Z
)Z [
;[ \
Task		 
<		 	
	TenantDto			 
>		 
CreateAsync		 
(		  
CreateTenantRequest		  3
request		4 ;
,		; <
Guid		= A
actorId		B I
,		I J
CancellationToken		K \
cancellationToken		] n
=		o p
default		q x
)		x y
;		y z
Task

 
SetActiveAsync

	 
(

 
Guid

 
tenantId

 %
,

% &
bool

' +
isActive

, 4
,

4 5
Guid

6 :
actorId

; B
,

B C
CancellationToken

D U
cancellationToken

V g
=

h i
default

j q
)

q r
;

r s
Task 
< 	
TenantAccessDto	 
> 
GetAccessAsync (
(( )
Guid) -
tenantId. 6
,6 7
CancellationToken8 I
cancellationTokenJ [
=\ ]
default^ e
)e f
;f g
Task 
SaveAccessAsync	 
( #
SaveTenantAccessRequest 0
request1 8
,8 9
Guid: >
actorId? F
,F G
CancellationTokenH Y
cancellationTokenZ k
=l m
defaultn u
)u v
;v w
Task (
ApplyModuleToAllTenantsAsync	 %
(% &
string& ,
	moduleKey- 6
,6 7
bool8 <
enabled= D
,D E
GuidF J
actorIdK R
,R S
CancellationTokenT e
cancellationTokenf w
=x y
default	z Å
)
Å Ç
;
Ç É
} 
public 
	interface "
IUserManagementService '
{ 
Task 
< 	
IReadOnlyList	 
< 
UserDto 
> 
>  
GetUsersAsync! .
(. /
Guid/ 3
tenantId4 <
,< =
CancellationToken> O
cancellationTokenP a
=b c
defaultd k
)k l
;l m
Task 
< 	
UserDto	 
> 
CreateUserAsync !
(! "
Guid" &
tenantId' /
,/ 0#
CreateTenantUserRequest1 H
requestI P
,P Q
GuidR V
actorIdW ^
,^ _
CancellationToken` q
cancellationToken	r É
=
Ñ Ö
default
Ü ç
)
ç é
;
é è
Task 
SetActiveAsync	 
( 
Guid 
tenantId %
,% &
Guid' +
userId, 2
,2 3
bool4 8
isActive9 A
,A B
GuidC G
actorIdH O
,O P
CancellationTokenQ b
cancellationTokenc t
=u v
defaultw ~
)~ 
;	 Ä
Task 
DeleteUserAsync	 
( 
Guid 
tenantId &
,& '
Guid( ,
userId- 3
,3 4
Guid5 9
actorId: A
,A B
CancellationTokenC T
cancellationTokenU f
=g h
defaulti p
)p q
;q r
Task 
< 	
PermissionMatrixDto	 
> $
GetPermissionMatrixAsync 6
(6 7
Guid7 ;
actorId< C
,C D
GuidE I
userIdJ P
,P Q
CancellationTokenR c
cancellationTokend u
=v w
defaultx 
)	 Ä
;
Ä Å
Task $
SaveUserPermissionsAsync	 !
(! "
Guid" &
actorId' .
,. /&
SaveUserPermissionsRequest0 J
requestK R
,R S
CancellationTokenT e
cancellationTokenf w
=x y
default	z Å
)
Å Ç
;
Ç É
} 
public 
	interface "
IAuthenticationService '
{ 
Task 
< 	
AuthenticatedUser	 
? 
> $
ValidateCredentialsAsync 5
(5 6
LoginRequest6 B
requestC J
,J K
CancellationTokenL ]
cancellationToken^ o
=p q
defaultr y
)y z
;z {
} 
public!! 
	interface!! 
IAuditService!! 
{"" 
Task## 
LogAsync##	 
(## 
Guid$$ 
?$$ 
actorId$$ 
,$$ 
Guid%% 
?%% 
tenantId%% 
,%% 
string&& 
action&& 
,&& 
string'' 

entityName'' 
,'' 
string(( 
?(( 
entityId(( 
=(( 
null(( 
,((  
string)) 
?)) 
details)) 
=)) 
null)) 
,)) 
CancellationToken** 
cancellationToken** +
=**, -
default**. 5
)**5 6
;**6 7
}++ Æ.
]C:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Administration\DTOs\UserDtos.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Administration  .
.. /
DTOs/ 3
;3 4
public 
sealed 
record 
UserDto 
( 
Guid 
Id	 
, 
string 

Email 
, 
string 

DisplayName 
, 
bool		 
IsActive			 
,		 
bool

 
IsHost

	 
,

 
IReadOnlyList 
< 
string 
> 
Roles 
,  
DateTime 
CreatedAtUtc 
) 
; 
public 
sealed 
class #
CreateTenantUserRequest +
{ 
public 

string 
Email 
{ 
get 
; 
set "
;" #
}$ %
=& '
string( .
.. /
Empty/ 4
;4 5
public 

string 
DisplayName 
{ 
get  #
;# $
set% (
;( )
}* +
=, -
string. 4
.4 5
Empty5 :
;: ;
public 

string 
Password 
{ 
get  
;  !
set" %
;% &
}' (
=) *
string+ 1
.1 2
Empty2 7
;7 8
public 

bool 
IsTenantAdmin 
{ 
get  #
;# $
set% (
;( )
}* +
} 
public 
sealed 
class 
PagePermissionInput '
{ 
public 

string 
PageKey 
{ 
get 
;  
set! $
;$ %
}& '
=( )
string* 0
.0 1
Empty1 6
;6 7
public 

bool 
	CanCreate 
{ 
get 
;  
set! $
;$ %
}& '
public 

bool 
CanRead 
{ 
get 
; 
set "
;" #
}$ %
public 

bool 
	CanUpdate 
{ 
get 
;  
set! $
;$ %
}& '
public 

bool 
	CanDelete 
{ 
get 
;  
set! $
;$ %
}& '
} 
public 
sealed 
class &
SaveUserPermissionsRequest .
{   
public!! 

Guid!! 
UserId!! 
{!! 
get!! 
;!! 
set!! !
;!!! "
}!!# $
public"" 

List"" 
<"" 
PagePermissionInput"" #
>""# $
Rows""% )
{""* +
get"", /
;""/ 0
set""1 4
;""4 5
}""6 7
=""8 9
["": ;
]""; <
;""< =
}## 
public%% 
sealed%% 
record%% 
PermissionRowDto%% %
(%%% &
string&& 

	ModuleKey&& 
,&& 
string'' 


ModuleName'' 
,'' 
string(( 

PageKey(( 
,(( 
string)) 

PageName)) 
,)) 
CrudPermission** 
Direct** 
,** 
CrudPermission++ 
	Inherited++ 
,++ 
CrudPermission,, 
	Effective,, 
),, 
;,, 
public.. 
sealed.. 
record.. 
PermissionMatrixDto.. (
(..( )
Guid// 
UserId//	 
,// 
string00 

DisplayName00 
,00 
string11 

Email11 
,11 
bool22 
IsTenantAdmin22	 
,22 
IReadOnlyList33 
<33 
PermissionRowDto33 "
>33" #
Rows33$ (
)33( )
;33) *
public55 
sealed55 
record55 
AuthenticatedUser55 &
(55& '
Guid66 
Id66	 
,66 
string77 

Email77 
,77 
string88 

DisplayName88 
,88 
bool99 
IsHost99	 
,99 
Guid:: 
?:: 	
TenantId::
 
,:: 
string;; 

?;;
 

TenantSlug;; 
,;; 
string<< 

?<<
 

TenantName<< 
,<< 
IReadOnlyList== 
<== 
string== 
>== 
Roles== 
)==  
;==  !
public?? 
sealed?? 
class?? 
LoginRequest??  
{@@ 
publicAA 

stringAA 
EmailAA 
{AA 
getAA 
;AA 
setAA "
;AA" #
}AA$ %
=AA& '
stringAA( .
.AA. /
EmptyAA/ 4
;AA4 5
publicBB 

stringBB 
PasswordBB 
{BB 
getBB  
;BB  !
setBB" %
;BB% &
}BB' (
=BB) *
stringBB+ 1
.BB1 2
EmptyBB2 7
;BB7 8
publicCC 

stringCC 
?CC 

TenantSlugCC 
{CC 
getCC  #
;CC# $
setCC% (
;CC( )
}CC* +
publicDD 

boolDD 

RememberMeDD 
{DD 
getDD  
;DD  !
setDD" %
;DD% &
}DD' (
}EE è'
_C:\Users\PTL\Documents\AI\MultiTERP\src\MultiTERP.Application\Administration\DTOs\TenantDtos.cs
	namespace 	
	MultiTERP
 
. 
Application 
.  
Administration  .
.. /
DTOs/ 3
;3 4
public 
sealed 
record 
	TenantDto 
( 
Guid 
Id	 
, 
string 

Name 
, 
string 

Slug 
, 
bool 
IsActive	 
, 
string 

?
 
Plan 
, 
DateTime		 
CreatedAtUtc		 
,		 
int

 
	UserCount

 
)

 
;

 
public 
sealed 
class 
CreateTenantRequest '
{ 
public 

string 
Name 
{ 
get 
; 
set !
;! "
}# $
=% &
string' -
.- .
Empty. 3
;3 4
public 

string 
Slug 
{ 
get 
; 
set !
;! "
}# $
=% &
string' -
.- .
Empty. 3
;3 4
public 

string 
? 
Plan 
{ 
get 
; 
set "
;" #
}$ %
=& '
$str( 2
;2 3
public 

string 
AdminDisplayName "
{# $
get% (
;( )
set* -
;- .
}/ 0
=1 2
string3 9
.9 :
Empty: ?
;? @
public 

string 

AdminEmail 
{ 
get "
;" #
set$ '
;' (
}) *
=+ ,
string- 3
.3 4
Empty4 9
;9 :
public 

string 
AdminPassword 
{  !
get" %
;% &
set' *
;* +
}, -
=. /
string0 6
.6 7
Empty7 <
;< =
public 

List 
< 
string 
> 
EnabledModules &
{' (
get) ,
;, -
set. 1
;1 2
}3 4
=5 6
[7 8
]8 9
;9 :
} 
public 
sealed 
record 
PageAccessDto "
(" #
string 

PageKey 
, 
string 

Name 
, 
string 

Route 
, 
string 

Description 
, 
bool 
	IsEnabled	 
) 
; 
public 
sealed 
record 
ModuleAccessDto $
($ %
string 

	ModuleKey 
, 
string   

Name   
,   
string!! 

Description!! 
,!! 
string"" 

Icon"" 
,"" 
bool## 
	IsEnabled##	 
,## 
IReadOnlyList$$ 
<$$ 
PageAccessDto$$ 
>$$  
Pages$$! &
)$$& '
;$$' (
public&& 
sealed&& 
record&& 
TenantAccessDto&& $
(&&$ %
Guid'' 
TenantId''	 
,'' 
string(( 


TenantName(( 
,(( 
string)) 


TenantSlug)) 
,)) 
bool** 
IsActive**	 
,** 
IReadOnlyList++ 
<++ 
ModuleAccessDto++ !
>++! "
Modules++# *
)++* +
;+++ ,
public-- 
sealed-- 
class-- #
SaveTenantAccessRequest-- +
{.. 
public// 

Guid// 
TenantId// 
{// 
get// 
;// 
set//  #
;//# $
}//% &
public00 

List00 
<00 
string00 
>00 
EnabledModules00 &
{00' (
get00) ,
;00, -
set00. 1
;001 2
}003 4
=005 6
[007 8
]008 9
;009 :
public11 

List11 
<11 
string11 
>11 
EnabledPages11 $
{11% &
get11' *
;11* +
set11, /
;11/ 0
}111 2
=113 4
[115 6
]116 7
;117 8
}22 
public44 
sealed44 
record44 
ApplyModuleRequest44 '
(44' (
string44( .
	ModuleKey44/ 8
,448 9
bool44: >
Enabled44? F
)44F G
;44G H