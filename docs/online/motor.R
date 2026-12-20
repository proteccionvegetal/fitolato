# FitoLab R local \u00b7 M\u00e9todos descriptivos originales con R base.
args <- commandArgs(trailingOnly=TRUE)
if(length(args)!=3L) stop("Uso: Rscript --vanilla fitolab.R modo entrada.csv salida.csv",call.=FALSE)
mode <- args[1]; path <- args[2]; output <- args[3]
err <- function(msg) stop(msg,call.=FALSE)
schema <- switch(mode,
  curvas=c("parcela","tratamiento","dia","valor"),
  incidencia=c("parcela","tratamiento","dia","afectadas","evaluadas"),
  concordancia=c("unidad","evaluador","referencia","estimado"),
  mapa=c("parcela","x","y","valor"),
  rendimiento=c("parcela","enfermedad","rinde"),
  err("An\u00e1lisis desconocido."))
ln <- readLines(path,encoding="UTF-8",warn=FALSE)
if(!length(ln)) err("El archivo est\u00e1 vac\u00edo.")
ln[1] <- sub("^\ufeff","",ln[1])
sep <- if(grepl(";",ln[1],fixed=TRUE)) ";" else ","
conn <- textConnection(ln,encoding="UTF-8")
raw <- tryCatch(read.table(conn,header=TRUE,sep=sep,quote='"',comment.char="",check.names=FALSE,
                           colClasses="character",fill=FALSE,na.strings=character(),row.names=NULL),
                finally=close(conn))
names(raw) <- tolower(trimws(names(raw)))
if(anyDuplicated(names(raw))||!all(schema %in% names(raw)))
 err(paste("Revis\u00e1 que est\u00e9n las columnas:",paste(schema,collapse=", ")))
if(nrow(raw)<1L||nrow(raw)>10000L)err("Carg\u00e1 de 1 a 10.000 registros.")
d <- raw[schema]
d[] <- lapply(d,trimws)
if(anyNA(d)||any(vapply(d,function(x) any(!nzchar(x)),logical(1))))err("Hay valores obligatorios vac\u00edos. No uses cero si no hubo medici\u00f3n.")
num <- function(x,n) {
 if(any(!grepl("^[+-]?(?:[0-9]+(?:[.,][0-9]+)?|[.,][0-9]+)$",x,perl=TRUE)))err(paste("Valor num\u00e9rico inv\u00e1lido en",n))
 v <- suppressWarnings(as.numeric(sub(",",".",x,fixed=TRUE)))
 if(any(!is.finite(v)))err(paste("Valor fuera de rango en",n))
 v
}
pct <- function(x,n) {v<-num(x,n);if(any(v<0|v>100))err(paste(n,": se esperaba un porcentaje entre 0 y 100."));v}
once <- function(x)if(anyDuplicated(x))err("Hay filas repetidas para una misma unidad. Revis\u00e1 los identificadores.")
if(mode %in% c("curvas","incidencia")){
 d$dia<-num(d$dia,"d\u00eda");if(any(d$dia<0))err("Los d\u00edas no pueden ser negativos.")
 if(mode=="incidencia"){
  a<-num(d$afectadas,"afectadas");n<-num(d$evaluadas,"evaluadas")
  if(any(a<0|n<=0|a>n|a!=floor(a)|n!=floor(n)))err("Us\u00e1 conteos enteros con evaluadas > 0 y afectadas entre cero y evaluadas.")
  d$valor<-100*a/n
 }else d$valor<-pct(d$valor,"valor")
 if(anyDuplicated(d[c("parcela","dia")]))err("Hay dos lecturas para la misma parcela y el mismo d\u00eda.")
 z<-lapply(unique(d$parcela),function(id){
  p<-d[d$parcela==id,];p<-p[order(p$dia),]
  if(length(unique(p$tratamiento))>1L)err(paste("Tratamientos distintos en la misma parcela:",id))
  j<-nrow(p);dt<-p$dia[j]-p$dia[1]
  area<-if(j>1L)sum(diff(p$dia)*(head(p$valor,-1L)+tail(p$valor,-1L))/2)else NA_real_
  data.frame(parcela=id,tratamiento=p$tratamiento[1],lecturas=j,inicio=p$dia[1],fin=p$dia[j],abcpe=area,
             abcpe_rel=if(j>1L)area/dt else NA_real_,
             audps=if(j>1L)area+dt*(p$valor[1]+p$valor[j])/(2*(j-1L))else NA_real_)
 })
 result<-do.call(rbind,z)
 v<-result[!is.na(result$abcpe),]
 if(nrow(v)>0L&&nrow(unique(v[c("inicio","fin")]))==1L){
  bars<-do.call(rbind,lapply(unique(v$tratamiento),function(g){
    a<-v$abcpe[v$tratamiento==g];data.frame(tratamiento=g,media=mean(a),parcelas=length(a))
  }))
  write.table(bars,paste0(output,".barras"),sep=";",dec=".",row.names=FALSE,qmethod="double",fileEncoding="UTF-8")
 }
 write.table(d[c("parcela","tratamiento","dia","valor")],paste0(output,".puntos"),sep=";",dec=".",row.names=FALSE,qmethod="double",fileEncoding="UTF-8")
}else if(mode=="concordancia"){
 x<-pct(d$referencia,"referencia");y<-pct(d$estimado,"estimado")
 if(anyDuplicated(d[c("unidad","evaluador")]))err("El mismo evaluador tiene dos lecturas de una unidad.")
 result<-do.call(rbind,lapply(unique(d$evaluador),function(k){
  a<-x[d$evaluador==k];b<-y[d$evaluador==k]
  da<-a-mean(a);db<-b-mean(b);den<-mean(da^2)+mean(db^2)+(mean(a)-mean(b))^2
  data.frame(evaluador=k,n=length(a),sesgo=mean(b-a),mae=mean(abs(b-a)),
             ccc=if(length(a)>1L&&den>0)2*mean(da*db)/den else NA_real_)
 }))
}else if(mode=="mapa"){
 once(d$parcela)
 result<-data.frame(parcela=d$parcela,x=num(d$x,"X"),y=num(d$y,"Y"),valor=pct(d$valor,"valor"))
}else{
 once(d$parcela)
 x<-pct(d$enfermedad,"enfermedad");y<-num(d$rinde,"rinde")
 if(any(y<0))err("El rendimiento no puede ser negativo.")
 if(length(x)<3L||length(unique(x))<2L)err("Necesit\u00e1s al menos tres parcelas y dos intensidades distintas.")
 write.table(data.frame(parcela=d$parcela,x=x,y=y),paste0(output,".puntos"),sep=";",dec=".",row.names=FALSE,qmethod="double",fileEncoding="UTF-8")
 fit<-stats::lm(y~x); co<-stats::coef(fit)
 result<-data.frame(n=length(x),pendiente=unname(co[2]),intercepto=unname(co[1]),
                    r2=if(length(unique(y))>1L)summary(fit)$r.squared else NA_real_)
}
isn<-vapply(result,is.numeric,logical(1))
result[isn]<-lapply(result[isn],function(x)round(x,6))
write.table(result,output,sep=";",dec=".",row.names=FALSE,na="",qmethod="double",fileEncoding="UTF-8")
