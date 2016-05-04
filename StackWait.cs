using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Karst
{
    class StackWait
    {
        private readonly Queue<int> queue = new Queue<int>();

        public bool PushAndWait(int n)
        {
            lock (queue)
            {
                // pushing
                queue.Enqueue(n);
                if (queue.Count > 1)
                {
                    // wait
                    Monitor.Wait(queue);

                    //Console.WriteLine("Queue len: " + queue.Count);

                    if ((queue.Count > 0) && (queue.Peek() == n))
                    {
                        return true;
                    }
                    else return false;
                }
                else return true;
            }
        }

        public bool PushAndWait()
        {
            return PushAndWait(Thread.CurrentThread.ManagedThreadId);
        }

        public void Release()
        {
            lock (queue)
            {
                //for (int i = 0; i < queue.Count; i++) Console.Write(queue.ElementAt(i) + " ");
                //Console.WriteLine();
                //Thread.Sleep(1000);

                queue.Dequeue();    // освобождаем очередь
                
                // оставляем только 1 элемент в очереди (последний)
                while (queue.Count > 1) queue.Dequeue();
                // wake up any blocked enqueue
                Monitor.PulseAll(queue);
            }
        }

    }
}
