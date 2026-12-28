using System;
using MindFusion.Diagramming.Avalonia;

namespace CircuitDesigner
{
    public class MatrixSolver
    {
        public static void VisualizeMatrix(double[,] matrix)
        {
            int rows = matrix.GetLength(0);
            int cols = matrix.GetLength(1);

            for (int i = 0; i < rows; i++)
            {
                string rowStr = "";
                for (int j = 0; j < cols; j++)
                {
                    rowStr += matrix[i, j] + " ";
                }
                Console.WriteLine(rowStr.TrimEnd());
            }
        }

        private static void PartialPivoting(double[,] A, double[] B, int k)
        {
            int n = A.GetLength(0);
            double biggestFound = Math.Abs(A[k, k]);
            int biggestFoundIndex = k;

            for (int r = k + 1; r < n; r++)
            {
                double value = Math.Abs(A[r, k]);
                if (value > biggestFound)
                {
                    biggestFound = value;
                    biggestFoundIndex = r;
                }
            }

            if (biggestFoundIndex != k)
            {
                for (int c = 0; c < n; c++)
                {
                    double tempA = A[k, c];
                    A[k, c] = A[biggestFoundIndex, c];
                    A[biggestFoundIndex, c] = tempA;
                }

                double tempB = B[k];
                B[k] = B[biggestFoundIndex];
                B[biggestFoundIndex] = tempB;
            }
        }

        public static double[] SolveMatrix(double[,] A, double[] B)
        {
            int n = B.Length;
            double[] X = new double[n];

            for (int i = 0; i < n; i++)
            {
                PartialPivoting(A, B, i);

                for (int j = i + 1; j < n; j++)
                {
                    if (A[i, i] == 0) continue;

                    double factor = A[j, i] / A[i, i];

                    for (int k = i; k < n; k++)
                    {
                        A[j, k] -= factor * A[i, k];
                    }

                    B[j] -= factor * B[i];
                }
            }

            for (int i = n - 1; i >= 0; i--)
            {
                double sum = B[i];
                for (int j = i + 1; j < n; j++)
                {
                    sum -= A[i, j] * X[j];
                }

                if (A[i, i] == 0)
                {
                    X[i] = 0;
                }
                else
                {
                    X[i] = sum / A[i, i];
                }
            }

            return X;
        }

        public static void Test()
        {
            double[,] A = {
                {  0.5,  0.0, -5.0 },
                { -0.1,  0.3, -0.2 },
                {  1.0,  0.4,  1.0 }
            };
            double[] B = { 9.0, 0.0, 0.0 };

            double[] result = SolveMatrix(A, B);

            Console.WriteLine("Solution Vector X:");
            for (int i = 0; i < result.Length; i++)
            {
                System.Diagnostics.Debug.WriteLine($"X[{i}] = {result[i]}");
            }
        }

        public MatrixSolver(DiagramView dv)
        {
            Test();
        }
    }
}