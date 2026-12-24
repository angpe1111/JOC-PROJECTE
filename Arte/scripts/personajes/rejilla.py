import cv2,sys
f,x0,y0,x1,y1,k,sal=sys.argv[1],*map(int,sys.argv[2:6]),float(sys.argv[6]),sys.argv[7]
im=cv2.imread(f)[y0:y1,x0:x1]; im=cv2.resize(im,None,fx=k,fy=k,interpolation=cv2.INTER_CUBIC)
for x in range((x0//50+1)*50,x1,50): X=int((x-x0)*k); cv2.line(im,(X,0),(X,im.shape[0]),(255,0,255) if x%100==0 else (200,200,0),1); cv2.putText(im,str(x),(X+2,12),0,.42,(0,0,255),1)
for y in range((y0//50+1)*50,y1,50): Y=int((y-y0)*k); cv2.line(im,(0,Y),(im.shape[1],Y),(255,0,255) if y%100==0 else (200,200,0),1); cv2.putText(im,str(y),(2,Y-3),0,.42,(0,0,255),1)
cv2.imwrite(sal,im,[1,90])
